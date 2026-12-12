using SocialMediaAppLibrary.Database;
using SocialMediaAppLibrary.Models;
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Runtime.InteropServices.JavaScript;
using System.Text;
using MySql.Data.MySqlClient;
using Org.BouncyCastle.Bcpg;

namespace SocialMediaAppLibrary.Repositories.Interfaces
{
    public class EventRepository: IEventRepository
    {
        private readonly IDbConnect _dbConnect;

        public EventRepository(IDbConnect dbConnect)
        {
            _dbConnect = dbConnect;
        }

        
        /// <summary>
        /// Creates a new event in the database, along with its images and the creator as the first attendee.
        /// All inserts run in one transaction, so either everything is saved or nothing is.
        /// </summary>
        /// <remarks>
        /// The method runs these inserts on the same connection and transaction:
        /// <list type="number">
        /// <item><description>Inserts the event into <c>events</c>. The city ID is looked up from <see cref="City.PostalCode"/>.</description></item>
        /// <item><description>Inserts the creator into <c>user_attends_event</c>, so the creator automatically attends their own event.</description></item>
        /// <item><description>For each image, inserts it into <c>images</c> and links it to the event in <c>event_images</c>.</description></item>
        /// </list>
        /// If any insert fails, the transaction is rolled back when it is disposed.
        /// </remarks>
        /// <param name="newEvent">
        /// The event to create. Must have a <see cref="Event.Creator"/> with an ID, a title, a description,
        /// start and end time, and a <see cref="Event.City"/> with a valid postal code.
        /// <see cref="Event.Institute"/> is optional.
        /// </param>
        /// <param name="cancellationToken">Token used to cancel the database operations if the request is aborted.</param>
        /// <returns>The same <see cref="Event"/> with its new <see cref="Event.Id"/> set.</returns>
        /// <exception cref="Exception">Thrown when the event, its attendee or its images could not be saved.</exception>
        public async Task<Event> WriteAsync(Event newEvent, CancellationToken cancellationToken)
        {
            
            await using MySqlConnection connection = await _dbConnect.ConnectAsync(cancellationToken);
            await using MySqlTransaction transaction = await connection.BeginTransactionAsync(cancellationToken);
            
            try
            {
                // Step 1: Insert into events table
                const string sqlEvents = """
                                   INSERT INTO events (creator_id, title, description, city_id, start_time, end_time, institute_id, field_of_study_id, is_sponsored, created_at)
                                   VALUES (@creator_id, @title, @description, (SELECT city_id FROM cities WHERE postal_code = @postal_code LIMIT 1),
                                   @start_time, @end_time, @institute_id, @field_of_study_id, @is_sponsored, @created_at)
                                   """;
                await using MySqlCommand cmdEvents = new MySqlCommand(sqlEvents, connection, transaction);
                
                cmdEvents.Parameters.AddWithValue("@creator_id", newEvent.Creator.Id);
                cmdEvents.Parameters.AddWithValue("@title", newEvent.Title);
                cmdEvents.Parameters.AddWithValue("@description", newEvent.Description);
                cmdEvents.Parameters.AddWithValue("@postal_code", newEvent.City.PostalCode);
                cmdEvents.Parameters.AddWithValue("@start_time", newEvent.StartTime);
                cmdEvents.Parameters.AddWithValue("@end_time", newEvent.EndTime);
                cmdEvents.Parameters.AddWithValue("@institute_id", (object?)newEvent.Institute?.Id ?? DBNull.Value);
                cmdEvents.Parameters.AddWithValue("@field_of_study_id", DBNull.Value);
                cmdEvents.Parameters.AddWithValue("@is_sponsored", newEvent.IsSponsored);
                cmdEvents.Parameters.AddWithValue("@created_at", DateTime.Now);

                await cmdEvents.ExecuteNonQueryAsync(cancellationToken);
                
                // New event's ID, needed for event_images and user_attends_event
                int eventId = (int)cmdEvents.LastInsertedId;
                
                // Step 2: Insert into user_attends_event table
                const string sqlAttendees = """
                                            INSERT INTO user_attends_event (user_id, event_id, created_at)
                                            VALUES (@user_id, @event_id, @created_at)
                                            """;
                await using MySqlCommand cmdAttendees = new MySqlCommand(sqlAttendees, connection, transaction);
                cmdAttendees.Parameters.AddWithValue("user_id", newEvent.Creator.Id);
                cmdAttendees.Parameters.AddWithValue("event_id", eventId);
                cmdAttendees.Parameters.AddWithValue("created_at", DateTime.Now);

                await cmdAttendees.ExecuteNonQueryAsync(cancellationToken);
                
                
                // Step 3: Insert into images and event_images tables
                const string sqlImages = """
                                         INSERT INTO images (file_name, alt_text, image_data, height, width, file_size, created_at)
                                         VALUES (@file_name, @alt_text, @image_data, @height, @width, @file_size, @created_at) 
                                         """;
                
                const string sqlEventImages = """
                                              INSERt INTO event_images (event_id, image_id)
                                              VALUES (@event_id, @image_id)
                                              """;
                
                foreach (Image image in newEvent.Images)
                {
                    await using MySqlCommand cmdImages = new MySqlCommand(sqlImages, connection, transaction);
                    
                    cmdImages.Parameters.AddWithValue("file_name", image.FileName);
                    cmdImages.Parameters.AddWithValue("@alt_text", image.AltText);
                    cmdImages.Parameters.AddWithValue("@image_data", image.ImageData);
                    cmdImages.Parameters.AddWithValue("@height", image.Height);
                    cmdImages.Parameters.AddWithValue("@width", image.Width);
                    cmdImages.Parameters.AddWithValue("@file_size", image.FileSize);
                    cmdImages.Parameters.AddWithValue("@created_at", DateTime.Now);
                    
                    await cmdImages.ExecuteNonQueryAsync(cancellationToken);
                    int imageId = (int)cmdImages.LastInsertedId;
                    
                    await using MySqlCommand cmdEventImages = new MySqlCommand(sqlEventImages, connection, transaction);
                    cmdEventImages.Parameters.AddWithValue("event_id", eventId);
                    cmdEventImages.Parameters.AddWithValue("image_id", imageId);
                    
                    await cmdEventImages.ExecuteNonQueryAsync(cancellationToken);
                }
                
                newEvent.Id = eventId;
                
                await transaction.CommitAsync();
                
                return newEvent;
            }
            catch (Exception ex)
            {
                throw new Exception("Couldn't create new event", ex);
            }
        }

        /// <summary>
        /// Retrieves an event by its unique identifier, including its location, target audience details,
        /// creator information, registered attendees, and gallery images.
        /// </summary>
        /// <param name="eventId">The unique identifier of the event to retrieve.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
        /// <returns>
        /// The matching <see cref="Event"/> if found and not deleted; otherwise, <see langword="null"/>.
        /// </returns>
        /// <exception cref="Exception">
        /// Thrown when an error occurs while querying or building the event from the database.
        /// </exception>
        public async Task<Event?> ReadByIdAsync(int eventId, CancellationToken cancellationToken)
        {
            try
            {
                await using MySqlConnection connection = await _dbConnect.ConnectAsync(cancellationToken);

                // STEP 1: Fetch the event with City, Institute, Field of study, Creator and Creator's profile image
                const string sql = """
                           SELECT
                               -- Event
                               e.event_id,
                               e.title,
                               e.description,
                               e.start_time,
                               e.end_time,
                               e.is_sponsored,
                               e.created_at,
                               e.updated_at,
                               e.deleted_at,

                               -- UserSummary (Creator)
                               u.user_id,
                               COALESCE(
                                   p.name_of_organization,
                                   CONCAT_WS(' ', s.first_name, s.last_name)
                               ) AS creator_display_name,

                               -- Creator ProfileImage
                               img.image_id,
                               img.file_name,
                               img.alt_text,
                               img.height,
                               img.width,

                               -- City
                               c.city_id,
                               c.name AS city_name,
                               c.postal_code,

                               -- Institute
                               i.institute_id,
                               i.name AS institute_name,
                               i.domain_name,

                               -- Field of study
                               f.field_of_study_id,
                               f.name AS field_of_study_name

                           FROM events e

                           LEFT JOIN cities c          ON e.city_id = c.city_id
                           LEFT JOIN institutes i      ON e.institute_id = i.institute_id
                           LEFT JOIN fields_of_study f ON e.field_of_study_id = f.field_of_study_id
                           LEFT JOIN users u           ON e.creator_id = u.user_id
                           LEFT JOIN students s        ON u.user_id = s.user_id
                           LEFT JOIN partners p        ON u.user_id = p.user_id
                           LEFT JOIN images img        ON u.image_id = img.image_id

                           WHERE e.event_id = @event_id
                             AND e.deleted_at IS NULL
                           """;

                await using MySqlCommand command = new MySqlCommand(sql, connection);
                command.Parameters.AddWithValue("@event_id", eventId);

                Event? eventItem = null;

                await using (DbDataReader reader = await command.ExecuteReaderAsync(cancellationToken))
                {
                    if (await reader.ReadAsync(cancellationToken))
                    {
                        eventItem = new Event();

                        eventItem.Id = reader.GetInt32(reader.GetOrdinal("event_id"));
                        eventItem.Title = reader.GetString(reader.GetOrdinal("title"));
                        eventItem.Description = reader.GetString(reader.GetOrdinal("description"));
                        eventItem.StartTime = reader.GetDateTime(reader.GetOrdinal("start_time"));
                        eventItem.EndTime = reader.GetDateTime(reader.GetOrdinal("end_time"));
                        eventItem.IsSponsored = reader.GetBoolean(reader.GetOrdinal("is_sponsored"));
                        eventItem.CreatedAt = reader.GetDateTime(reader.GetOrdinal("created_at"));

                        eventItem.UpdatedAt = reader.IsDBNull(reader.GetOrdinal("updated_at"))
                            ? null
                            : reader.GetDateTime(reader.GetOrdinal("updated_at"));

                        eventItem.DeletedAt = reader.IsDBNull(reader.GetOrdinal("deleted_at"))
                            ? null
                            : reader.GetDateTime(reader.GetOrdinal("deleted_at"));

                        // City
                        if (!reader.IsDBNull(reader.GetOrdinal("city_id")))
                        {
                            City city = new City
                            {
                                Id = reader.GetInt32(reader.GetOrdinal("city_id")),
                                Name = reader.GetString(reader.GetOrdinal("city_name")),
                                PostalCode = reader.GetString(reader.GetOrdinal("postal_code"))
                            };
                            eventItem.City = city;
                        }

                        // Institute (optional)
                        if (!reader.IsDBNull(reader.GetOrdinal("institute_id")))
                        {
                            Institute institute = new Institute
                            {
                                Id = reader.GetInt32(reader.GetOrdinal("institute_id")),
                                Name = reader.GetString(reader.GetOrdinal("institute_name")),
                                DomainName = reader.GetString(reader.GetOrdinal("domain_name"))
                            };
                            eventItem.Institute = institute;
                        }

                        // Creator (UserSummary)
                        if (!reader.IsDBNull(reader.GetOrdinal("user_id")))
                        {
                            UserSummary creator = new UserSummary
                            {
                                Id = reader.GetInt32(reader.GetOrdinal("user_id")),
                                DisplayName = reader.GetString(reader.GetOrdinal("creator_display_name"))
                            };

                            if (!reader.IsDBNull(reader.GetOrdinal("image_id")))
                            {
                                Image profileImage = new Image
                                {
                                    Id = reader.GetInt32(reader.GetOrdinal("image_id")),
                                    FileName = reader.GetString(reader.GetOrdinal("file_name")),
                                    AltText = reader.IsDBNull(reader.GetOrdinal("alt_text"))
                                        ? string.Empty
                                        : reader.GetString(reader.GetOrdinal("alt_text")),
                                    Height = reader.GetInt32(reader.GetOrdinal("height")),
                                    Width = reader.GetInt32(reader.GetOrdinal("width"))
                                };
                                creator.ProfileImage = profileImage;
                            }

                            eventItem.Creator = creator;
                        }

                        // Field of study (optional)
                        eventItem.FieldOfStudy = reader.IsDBNull(reader.GetOrdinal("field_of_study_name"))
                            ? null
                            : reader.GetString(reader.GetOrdinal("field_of_study_name"));
                    }
                }

                if (eventItem == null)
                {
                    return null;
                }

                // STEP 2: Load attendees for this event
                const string sqlAttendees = """
                                    SELECT
                                        users.user_id,
                                        COALESCE(
                                            partners.name_of_organization,
                                            CONCAT_WS(' ', students.first_name, students.last_name)
                                        ) AS display_name,

                                        images.image_id,
                                        images.file_name,
                                        images.alt_text,
                                        images.height,
                                        images.width

                                    FROM user_attends_event

                                    JOIN users        ON user_attends_event.user_id = users.user_id
                                    LEFT JOIN partners ON users.user_id = partners.user_id
                                    LEFT JOIN students ON users.user_id = students.user_id
                                    LEFT JOIN images   ON users.image_id = images.image_id

                                    WHERE user_attends_event.event_id = @event_id
                                      AND users.deleted_at IS NULL
                                    """;

                await using MySqlCommand commandAttendees = new MySqlCommand(sqlAttendees, connection);
                commandAttendees.Parameters.AddWithValue("@event_id", eventId);

                await using (DbDataReader readerAttendees = await commandAttendees.ExecuteReaderAsync(cancellationToken))
                {
                    while (await readerAttendees.ReadAsync(cancellationToken))
                    {
                        UserSummary attendee = new UserSummary
                        {
                            Id = readerAttendees.GetInt32(readerAttendees.GetOrdinal("user_id")),
                            DisplayName = readerAttendees.GetString(readerAttendees.GetOrdinal("display_name"))
                        };

                        if (!readerAttendees.IsDBNull(readerAttendees.GetOrdinal("image_id")))
                        {
                            Image attendeeImage = new Image
                            {
                                Id = readerAttendees.GetInt32(readerAttendees.GetOrdinal("image_id")),
                                FileName = readerAttendees.GetString(readerAttendees.GetOrdinal("file_name")),
                                AltText = readerAttendees.IsDBNull(readerAttendees.GetOrdinal("alt_text"))
                                    ? string.Empty
                                    : readerAttendees.GetString(readerAttendees.GetOrdinal("alt_text")),
                                Height = readerAttendees.GetInt32(readerAttendees.GetOrdinal("height")),
                                Width = readerAttendees.GetInt32(readerAttendees.GetOrdinal("width"))
                            };
                            attendee.ProfileImage = attendeeImage;
                        }

                        eventItem.Attendees.TryAdd(attendee.Id, attendee);
                    }
                }

                // STEP 3: Load event gallery images for this event
                const string sqlImages = """
                                 SELECT
                                     images.image_id,
                                     images.file_name,
                                     images.alt_text,
                                     images.height,
                                     images.width

                                 FROM event_images

                                 JOIN images ON event_images.image_id = images.image_id

                                 WHERE event_images.event_id = @event_id

                                 ORDER BY images.image_id
                                 """;

                await using MySqlCommand commandImages = new MySqlCommand(sqlImages, connection);
                commandImages.Parameters.AddWithValue("@event_id", eventId);

                await using (DbDataReader readerImages = await commandImages.ExecuteReaderAsync(cancellationToken))
                {
                    while (await readerImages.ReadAsync(cancellationToken))
                    {
                        Image eventImage = new Image
                        {
                            Id = readerImages.GetInt32(readerImages.GetOrdinal("image_id")),
                            FileName = readerImages.GetString(readerImages.GetOrdinal("file_name")),
                            AltText = readerImages.IsDBNull(readerImages.GetOrdinal("alt_text"))
                                ? string.Empty
                                : readerImages.GetString(readerImages.GetOrdinal("alt_text")),
                            Height = readerImages.GetInt32(readerImages.GetOrdinal("height")),
                            Width = readerImages.GetInt32(readerImages.GetOrdinal("width"))
                        };

                        eventItem.Images.Add(eventImage);
                    }
                }

                return eventItem;
            }
            catch (Exception ex)
            {
                throw new Exception($"Couldn't load event with ID {eventId}", ex);
            }
        }

        public Task<List<Event>> ReadAllAsync(CancellationToken cancellationtoken)
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// Updates an existing event in the database, including its images. All updates run in one transaction, so either everything is saved or nothing is.
        /// Existing images are deleted and replaced with the new set of images provided in the <paramref name="entity"/> parameter.
        /// </summary>
        /// <param name="id">The ID of the event to update.</param>
        /// <param name="entity">The updated event data.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <exception cref="Exception">Thrown when the event or its images could not be updated.</exception>
        /// <exception cref="InvalidOperationException">Thrown when attempting to update an event that has already concluded.</exception>
        /// <exception cref="KeyNotFoundException">Thrown when the event with the specified ID is not found.</exception>
        /// <returns>The updated event.</returns>
        public async Task<Event> UpdateAsync(int id, Event entity, CancellationToken cancellationToken)
        {
            const string sql = """
            UPDATE events
            SET
                title = @title,
                description = @description,
                start_time = @start_time,
                end_time = @end_time,
                city_id = (SELECT city_id FROM cities WHERE postal_code = @postal_code LIMIT 1),
                institute_id = @institute_id,
                updated_at = NOW()
            WHERE event_id = @event_id
                AND deleted_at IS NULL
                AND start_time < end_time;

            SELECT updated_at FROM events WHERE event_id = @event_id;
            """;

            const string sqlDeleteImages = """
            DELETE FROM images
            WHERE image_id IN (
                SELECT image_id FROM event_images WHERE event_id = @event_id
            );
            """;

            const string sqlInsertImages = """
            INSERT INTO images (file_name, alt_text, image_data, height, width, file_size)
            VALUES (@file_name, @alt_text, @image_data, @height, @width, @file_size);

            SELECT LAST_INSERT_ID();
            """;

            const string sqlEventImages = """
            INSERT INTO event_images (event_id, image_id)
            VALUES (@event_id, @image_id);
            """;

            // If the event date has concluded, prevent the event update
            if (entity.EndTime < DateTime.Now)
            {
                throw new InvalidOperationException("Cannot update an event that has already concluded.");
            }

            await using MySqlConnection connection = await _dbConnect.ConnectAsync(cancellationToken);

            await using MySqlTransaction transaction = await connection.BeginTransactionAsync(cancellationToken);

            try
            {
                // Step 1: Update the event details
                await using MySqlCommand eventCommand = new MySqlCommand(sql, connection, transaction);

                eventCommand.Parameters.AddWithValue("@title", entity.Title);
                eventCommand.Parameters.AddWithValue("@description", entity.Description);
                eventCommand.Parameters.AddWithValue("@start_time", entity.StartTime);
                eventCommand.Parameters.AddWithValue("@end_time", entity.EndTime);
                eventCommand.Parameters.AddWithValue("@postal_code", entity.City.PostalCode);
                eventCommand.Parameters.AddWithValue("@institute_id", entity.Institute?.Id ?? (object)DBNull.Value);
                eventCommand.Parameters.AddWithValue("@event_id", id);

                await using DbDataReader eventReader = await eventCommand.ExecuteReaderAsync(cancellationToken);

                if (!await eventReader.ReadAsync(cancellationToken))
                {
                    throw new KeyNotFoundException($"Event with ID {id} not found for update.");
                }

                entity.UpdatedAt = eventReader.GetDateTime(eventReader.GetOrdinal("updated_at"));

                await eventReader.CloseAsync();

                // Step 2: Delete existing images for the event (if any) and insert new ones
                await using MySqlCommand deleteImagesCommand = new MySqlCommand(sqlDeleteImages, connection, transaction);

                deleteImagesCommand.Parameters.AddWithValue("@event_id", id);

                await deleteImagesCommand.ExecuteNonQueryAsync(cancellationToken);

                // Step 3: Insert new images and link them to the event
                foreach (Image image in entity.Images)
                {
                    await using MySqlCommand insertImageCommand = new MySqlCommand(sqlInsertImages, connection, transaction);

                    insertImageCommand.Parameters.AddWithValue("@file_name", image.FileName);
                    insertImageCommand.Parameters.AddWithValue("@alt_text", image.AltText);
                    insertImageCommand.Parameters.AddWithValue("@image_data", image.ImageData);
                    insertImageCommand.Parameters.AddWithValue("@height", image.Height);
                    insertImageCommand.Parameters.AddWithValue("@width", image.Width);
                    insertImageCommand.Parameters.AddWithValue("@file_size", image.FileSize);

                    object? result = await insertImageCommand.ExecuteScalarAsync(cancellationToken);

                    if (result == null || result == DBNull.Value)
                    {
                        throw new Exception("Failed to retrieve the ID of the newly inserted image.");
                    }

                    image.Id = Convert.ToInt32(result);


                    // Link the new image to the event
                    await using MySqlCommand linkEventImageCommand = new MySqlCommand(sqlEventImages, connection, transaction);

                    linkEventImageCommand.Parameters.AddWithValue("@event_id", id);
                    linkEventImageCommand.Parameters.AddWithValue("@image_id", image.Id);

                    int eventImagesRowsAffected = await linkEventImageCommand.ExecuteNonQueryAsync(cancellationToken);

                    if (eventImagesRowsAffected == 0)
                    {
                        throw new Exception($"Failed to link image with ID {image.Id} to event with ID {id}.");
                    }
                }

                // Commit the transaction if all operations succeed
                await transaction.CommitAsync(cancellationToken);
                return entity;
            }
            catch (Exception)
            {
                await transaction.RollbackAsync(CancellationToken.None);
                throw;
            }
        }

        /// <summary>
        /// Soft-deletes a post by setting its <c>deleted_at</c> timestamp and returns the updated event.
        /// </summary>
        /// <param name="id">The ID of the event to delete.</param>
        /// <param name="cancellationToken">The cancellation token.</param>
        /// <returns>The deleted event.</returns>
        /// <exception cref="KeyNotFoundException">Thrown when the event with the specified ID is not found.</exception>
        public async Task<Event> DeleteAsync(int id, CancellationToken cancellationToken)
        {
            const string sqlSelect = """
            SELECT
                e.event_id,
                e.title,
                e.description,
                e.start_time,
                e.end_time,
                e.is_sponsored,
                e.created_at,
                e.updated_at,
                
                u.user_id,
                COALESCE(
                    p.name_of_organization,
                    CONCAT_WS(' ', s.first_name, s.last_name)
                ) AS creator_display_name,

                user_image.image_id AS profile_image_id,
                user_image.file_name AS profile_image_file_name,
                user_image.alt_text AS profile_image_alt_text,
                user_image.height AS profile_image_height,
                user_image.width AS profile_image_width,

                event_img.image_id   AS event_image_id,
                event_img.file_name  AS event_image_file_name,
                event_img.alt_text   AS event_image_alt_text,
                event_img.height     AS event_image_height,
                event_img.width      AS event_image_width,
                event_img.file_size  AS event_image_file_size,
                event_img.created_at AS event_image_created_at,

                c.city_id,
                c.name AS city_name,
                c.postal_code,

                i.institute_id,
                i.name AS institute_name,
                
                f.field_of_study_id,
                f.name AS field_of_study_name

            FROM events e

            LEFT JOIN users u 
                ON e.creator_id = u.user_id

            LEFT JOIN students s
                ON u.user_id = s.user_id

            LEFT JOIN partners p
                ON u.user_id = p.user_id

            LEFT JOIN images user_image
                ON u.image_id = user_image.image_id

            LEFT JOIN event_images ei
                ON e.event_id = ei.event_id

            LEFT JOIN images event_img
                ON ei.image_id = event_img.image_id

            LEFT JOIN cities c
                ON e.city_id = c.city_id
                
            LEFT JOIN institutes i
                ON e.institute_id = i.institute_id

            LEFT JOIN fields_of_study f
                ON e.field_of_study_id = f.field_of_study_id

            WHERE e.event_id = @event_id AND e.deleted_at IS NULL;
            """;

            const string sqlDelete = """
            UPDATE events
            SET deleted_at = @deleted_at
            WHERE event_id = @event_id AND deleted_at IS NULL;
            """;

            await using MySqlConnection connection = await _dbConnect.ConnectAsync();
            await using MySqlCommand selectCommand = new MySqlCommand(sqlSelect, connection);

            selectCommand.Parameters.AddWithValue("@event_id", id);

            await using DbDataReader reader = await selectCommand.ExecuteReaderAsync(cancellationToken);

            if (!await reader.ReadAsync(cancellationToken))
            {
                throw new KeyNotFoundException($"Event with ID {id} not found.");
            }

            // Cache column ordinals
            int eventIdOrdinal = reader.GetOrdinal("event_id");
            int userIdOrdinal = reader.GetOrdinal("user_id");
            int displayNameOrdinal = reader.GetOrdinal("creator_display_name");
            int titleOrdinal = reader.GetOrdinal("title");
            int descriptionOrdinal = reader.GetOrdinal("description");
            int startTimeOrdinal = reader.GetOrdinal("start_time");
            int endTimeOrdinal = reader.GetOrdinal("end_time");
            int isSponsoredOrdinal = reader.GetOrdinal("is_sponsored");
            int createdAtOrdinal = reader.GetOrdinal("created_at");
            int updatedAtOrdinal = reader.GetOrdinal("updated_at");

            int profileImageIdOrdinal = reader.GetOrdinal("profile_image_id");
            int profileImageFileNameOrdinal = reader.GetOrdinal("profile_image_file_name");
            int profileImageAltTextOrdinal = reader.GetOrdinal("profile_image_alt_text");
            int profileImageHeightOrdinal = reader.GetOrdinal("profile_image_height");
            int profileImageWidthOrdinal = reader.GetOrdinal("profile_image_width");

            int eventImageIdOrdinal = reader.GetOrdinal("event_image_id");
            int eventImageFileNameOrdinal = reader.GetOrdinal("event_image_file_name");
            int eventImageAltTextOrdinal = reader.GetOrdinal("event_image_alt_text");
            int eventImageHeightOrdinal = reader.GetOrdinal("event_image_height");
            int eventImageWidthOrdinal = reader.GetOrdinal("event_image_width");
            int eventImageFileSizeOrdinal = reader.GetOrdinal("event_image_file_size");
            int eventImageCreatedAtOrdinal = reader.GetOrdinal("event_image_created_at");

            int cityIdOrdinal = reader.GetOrdinal("city_id");
            int cityNameOrdinal = reader.GetOrdinal("city_name");
            int postalCodeOrdinal = reader.GetOrdinal("postal_code");

            int instituteIdOrdinal = reader.GetOrdinal("institute_id");
            int instituteNameOrdinal = reader.GetOrdinal("institute_name");

            int fieldOfStudyIdOrdinal = reader.GetOrdinal("field_of_study_id");
            int fieldOfStudyNameOrdinal = reader.GetOrdinal("field_of_study_name");

            // Populate the creator's profile image if one exists
            Image? profileImage = null;
            if (!reader.IsDBNull(profileImageIdOrdinal))
            {
                profileImage = new Image
                {
                    Id = reader.GetInt32(profileImageIdOrdinal),
                    FileName = reader.GetString(profileImageFileNameOrdinal),
                    AltText = reader.GetString(profileImageAltTextOrdinal),
                    Height = reader.GetInt32(profileImageHeightOrdinal),
                    Width = reader.GetInt32(profileImageWidthOrdinal)
                };
            }

            // Populate the creator's details
            UserSummary creator = new UserSummary
            {
                Id = reader.GetInt32(userIdOrdinal),
                DisplayName = reader.GetString(displayNameOrdinal),
                ProfileImage = profileImage
            };

            // Populate the city details
            City city = new City
            {
                Id = reader.GetInt32(cityIdOrdinal),
                Name = reader.GetString(cityNameOrdinal),
                PostalCode = reader.GetString(postalCodeOrdinal)
            };

            // Populate the institute details if one exists
            Institute? institute = null;
            if (!reader.IsDBNull(instituteIdOrdinal))
            {
                institute = new Institute
                {
                    Id = reader.GetInt32(instituteIdOrdinal),
                    Name = reader.GetString(instituteNameOrdinal)
                };
            }

            // Populate the field of study if one exists
            string? fieldOfStudy = null;
            if (!reader.IsDBNull(fieldOfStudyIdOrdinal))
            {
                fieldOfStudy = reader.GetString(fieldOfStudyNameOrdinal);
            }

            // Populate the event details
            Event eventToDelete = new Event
            {
                Id = reader.GetInt32(eventIdOrdinal),
                Title = reader.GetString(titleOrdinal),
                Description = reader.GetString(descriptionOrdinal),
                StartTime = reader.GetDateTime(startTimeOrdinal),
                EndTime = reader.GetDateTime(endTimeOrdinal),
                IsSponsored = reader.GetBoolean(isSponsoredOrdinal),
                CreatedAt = reader.GetDateTime(createdAtOrdinal),
                UpdatedAt = reader.IsDBNull(updatedAtOrdinal) ? null : reader.GetDateTime(updatedAtOrdinal),
                Creator = creator,
                City = city,
                Institute = institute,
                FieldOfStudy = fieldOfStudy,
                Images = new List<Image>()
            };

            // Populate the event's associated images
            do
            {
                if (!reader.IsDBNull(eventImageIdOrdinal))
                {
                    Image postImage = new Image
                    {
                        Id = reader.GetInt32(eventImageIdOrdinal),
                        FileName = reader.GetString(eventImageFileNameOrdinal),
                        AltText = reader.GetString(eventImageAltTextOrdinal),
                        Height = reader.GetInt32(eventImageHeightOrdinal),
                        Width = reader.GetInt32(eventImageWidthOrdinal),
                        FileSize = reader.GetInt32(eventImageFileSizeOrdinal),
                        CreatedAt = reader.GetDateTime(eventImageCreatedAtOrdinal)
                    };

                    eventToDelete.Images.Add(postImage);
                }

            } while (await reader.ReadAsync(cancellationToken));

            await reader.CloseAsync();

            // Now delete the event
            await using MySqlCommand deleteCommand = new MySqlCommand(sqlDelete, connection);

            deleteCommand.Parameters.AddWithValue("@deleted_at", DateTime.Now);
            deleteCommand.Parameters.AddWithValue("@event_id", id);

            int rowsAffected = await deleteCommand.ExecuteNonQueryAsync(cancellationToken);

            if (rowsAffected == 0)
            {
                throw new KeyNotFoundException($"Failed to delete event with ID {id}.");
            }

            return eventToDelete;
        }

        
        /// <summary>
        /// Retrieves one page of upcoming events, optionally filtered by whether they are sponsored.
        /// An event counts as upcoming when it has not ended yet and is not deleted. Events are ordered by start time, soonest first.
        /// </summary>
        /// <remarks>
        /// The method runs four queries on the same connection:
        /// <list type="number">
        /// <item><description>Counts all matching events, used for <see cref="GenericPaginatedResult{T}.TotalCount"/>.</description></item>
        /// <item><description>Fetches one page of events with their creator, city, institute and field of study.
        /// One extra event is fetched to determine whether a next page exists, and is removed before returning.</description></item>
        /// <item><description>Fetches attendees and adds them to each event's <see cref="Event.Attendees"/>.</description></item>
        /// <item><description>Fetches event images and adds them to each event's <see cref="Event.Images"/>.</description></item>
        /// </list>
        /// </remarks>
        /// <param name="paginationOptions">The page number and page size to retrieve.</param>
        /// <param name="isSponsored">
        /// <c>true</c> for only sponsored events, <c>false</c> for only non-sponsored events,
        /// or <c>null</c> for all events.
        /// </param>
        /// <param name="cancellationToken">Token used to cancel the database operations if the request is aborted.</param>
        /// <returns>
        /// A <see cref="GenericPaginatedResult{T}"/> containing the events on the requested page,
        /// whether more pages exist, and the total number of matching events.
        /// </returns>
        /// <exception cref="Exception">Thrown when the events could not be loaded from the database.</exception>
        public async Task<GenericPaginatedResult<Event>> ReadAllUpcomingEventsAsync(PaginationOptions paginationOptions, bool? isSponsored, CancellationToken cancellationToken)
        {
            try
            {
                await using MySqlConnection connection = await _dbConnect.ConnectAsync(cancellationToken);

                
                // STEP 1: Count all matching events 
                // COUNT(*) returns only the number of rows, but not the row values.
                const string countSql = """
                                        SELECT COUNT(*)
                                        FROM events
                                        WHERE end_time > @now
                                          AND deleted_at IS NULL
                                          AND (@is_sponsored IS NULL OR is_sponsored = @is_sponsored)
                                        """;

                await using MySqlCommand countCommand = new MySqlCommand(countSql, connection);
                countCommand.Parameters.AddWithValue("@now", DateTime.Now);
                
                // null check on isSponsored
                if (isSponsored == null)
                {
                    countCommand.Parameters.AddWithValue("@is_sponsored", DBNull.Value);
                }
                else
                {
                    countCommand.Parameters.AddWithValue("@is_sponsored", isSponsored);
                }

                int totalCount = Convert.ToInt32(await countCommand.ExecuteScalarAsync(cancellationToken));
                
                // STEP 2: Fetch one page of events (+1 extra to detect whether a next page exists)
                // e = events, c = cities, i = institutes, f = fields_of_study,
                // u = users, s = students, p = partners, img = the creator's profile image
                const string sql = """
                                   SELECT  
                                   
                                   -- Event
                                   e.event_id,
                                   e.title,
                                   e.description,
                                   e.start_time,
                                   e.end_time,
                                   e.is_sponsored,
                                   e.created_at,
                                   e.updated_at,
                                   
                                   -- UserSummary
                                   u.user_id,
                                   COALESCE(
                                       p.name_of_organization,
                                       CONCAT_WS(' ', s.first_name, s.last_name)
                                   ) AS creator_display_name,
                                   
                                   -- UserSummeryProfileImage
                                   img.image_id,
                                   img.file_name,
                                   img.alt_text,
                                   img.height,
                                   img.width,
                                   
                                   -- City
                                   c.city_id,
                                   c.name AS city_name,
                                   c.postal_code,
                                   
                                   -- Institute
                                   i.institute_id,
                                   i.name AS institute_name,
                                   i.domain_name,
                                   
                                   -- Field of study
                                   f.field_of_study_id,
                                   f.name AS field_of_study_name
                                   
                                   FROM events e
                                   
                                   LEFT JOIN cities c ON e.city_id = c.city_id
                                   LEFT JOIN institutes i ON e.institute_id = i.institute_id
                                   LEFT JOIN fields_of_study f ON e.field_of_study_id = f.field_of_study_id
                                   LEFT JOIN users u ON e.creator_id = u.user_id
                                   LEFT JOIN students s ON u.user_id = s.user_id
                                   LEFT JOIN partners p ON u.user_id = p.user_id
                                   LEFT JOIN images img ON u.image_id = img.image_id
                                   
                                   WHERE e.end_time > @DateTimeNow AND e.deleted_at IS NULL
                                   AND (@is_sponsored IS NULL OR e.is_sponsored = @is_sponsored) 
                                   
                                   ORDER BY e.start_time ASC, e.event_id ASC
                                   LIMIT @page_size_plus_one OFFSET @offset
                                   """;

                await using MySqlCommand command = new MySqlCommand(sql, connection);
                command.Parameters.AddWithValue("DateTimeNow", DateTime.Now);
                command.Parameters.AddWithValue("@page_size_plus_one", paginationOptions.PageSize + 1);
                
                // Page 1 skips 0 rows, page 2 skips value of Pagesize, page 3 skips value of PageSize * 2 etc...
                command.Parameters.AddWithValue("@offset", (paginationOptions.PageNumber - 1) * paginationOptions.PageSize);
                
                if (isSponsored == null)
                {
                    command.Parameters.AddWithValue("@is_sponsored", DBNull.Value);
                }
                else
                {
                    command.Parameters.AddWithValue("@is_sponsored", isSponsored);
                }
                
                await using DbDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

                // Building Object
                List<Event> allUpcomingEvents = new List<Event>();
                Dictionary<int, Event> eventsById = new Dictionary<int, Event>();
                
                while (await reader.ReadAsync(cancellationToken))
                {
                    Event upcomingEvent = new Event();
                    
                    // event table
                    upcomingEvent.Id = reader.GetInt32(reader.GetOrdinal("event_id"));
                    upcomingEvent.Title = reader.GetString(reader.GetOrdinal("title"));
                    upcomingEvent.Description = reader.GetString(reader.GetOrdinal("description"));
                    upcomingEvent.StartTime = reader.GetDateTime(reader.GetOrdinal("start_time"));
                    upcomingEvent.EndTime = reader.GetDateTime(reader.GetOrdinal("end_time"));
                    upcomingEvent.IsSponsored = reader.GetBoolean(reader.GetOrdinal("is_sponsored"));
                    upcomingEvent.CreatedAt = reader.GetDateTime(reader.GetOrdinal("created_at"));
                    
                    // checking if updated_at is null in DB
                    if (reader.IsDBNull(reader.GetOrdinal("updated_at")))
                    {
                        upcomingEvent.UpdatedAt = null;
                    }
                    else
                    {
                        upcomingEvent.UpdatedAt = reader.GetDateTime(reader.GetOrdinal("updated_at"));
                    }
                    
                    // Building city 
                    City city = new City();
                    city.Id = reader.GetInt32(reader.GetOrdinal("city_id"));
                    city.Name = reader.GetString(reader.GetOrdinal("city_name"));
                    city.PostalCode = reader.GetString(reader.GetOrdinal("postal_code"));

                    upcomingEvent.City = city;

                    // Building Institute (optional, can be NULL)
                    if (reader.IsDBNull(reader.GetOrdinal("institute_id")))
                    {
                        upcomingEvent.Institute = null;
                    }
                    else
                    {
                        Institute institute = new Institute();
                        institute.Id = reader.GetInt32(reader.GetOrdinal("institute_id"));
                        institute.Name = reader.GetString(reader.GetOrdinal("institute_name"));
                        institute.DomainName = reader.GetString(reader.GetOrdinal("domain_name"));

                        upcomingEvent.Institute = institute;
                    }
                    
                    // Building userSummery
                    UserSummary userSummary = new UserSummary();
                    userSummary.Id = reader.GetInt32(reader.GetOrdinal("user_id"));
                    userSummary.DisplayName = reader.GetString(reader.GetOrdinal("creator_display_name"));

                    if (reader.IsDBNull(reader.GetOrdinal("image_id")))
                    {
                        userSummary.ProfileImage = null;
                    }
                    else
                    {
                        Image profileImage = new Image();
                        profileImage.Id = reader.GetInt32(reader.GetOrdinal("image_id"));
                        
                        profileImage.FileName = reader.GetString(reader.GetOrdinal("file_name"));

                        if (reader.IsDBNull(reader.GetOrdinal("alt_text")))
                        {
                            profileImage.AltText = string.Empty;
                        }
                        else
                        {
                            profileImage.AltText = reader.GetString(reader.GetOrdinal("alt_text"));
                        }

                        profileImage.Height = reader.GetInt32(reader.GetOrdinal("height"));
                        profileImage.Width = reader.GetInt32(reader.GetOrdinal("width"));

                        userSummary.ProfileImage = profileImage;
                        
                    }
                    
                    
                    upcomingEvent.Creator = userSummary;

                    // Building Field of study - can be null!
                    if (reader.IsDBNull(reader.GetOrdinal("field_of_study_name")))
                    {
                        upcomingEvent.FieldOfStudy = null;
                    }
                    else
                    {
                        upcomingEvent.FieldOfStudy = reader.GetString(reader.GetOrdinal("field_of_study_name"));
                    }
                    
                    allUpcomingEvents.Add(upcomingEvent);
                    
                    // stores the event in the dictionary
                    eventsById[upcomingEvent.Id] = upcomingEvent;
                }
                
                await reader.CloseAsync();

                // STEP 3: Remove the extra event and decide HasMore
                // If we got PageSize + 1 events, a next page exists.
                bool hasMore = false;

                if (allUpcomingEvents.Count > paginationOptions.PageSize)
                {
                    hasMore = true;
                }
                
                // if there's 11 events, throw the last event away, so we only send back 10
                if (hasMore)
                {
                    Event extraEvent = allUpcomingEvents[allUpcomingEvents.Count - 1];

                    allUpcomingEvents.RemoveAt(allUpcomingEvents.Count - 1);
                    eventsById.Remove(extraEvent.Id);
                }
                
                // STEP 4: Load attendees and attach them to their events
                const string sqlAttendees = """
                                            SELECT
                                                user_attends_event.event_id,
                                            
                                                -- Attendee (UserSummary)
                                                users.user_id,
                                                COALESCE(
                                                    partners.name_of_organization,
                                                    CONCAT_WS(' ', students.first_name, students.last_name)
                                                ) AS display_name,
                                            
                                                -- Attendee profile image
                                                images.image_id,
                                                images.file_name,
                                                images.alt_text,
                                                images.height,
                                                images.width
                                            
                                            FROM user_attends_event
                                            
                                            JOIN events     ON user_attends_event.event_id = events.event_id
                                            JOIN users      ON user_attends_event.user_id = users.user_id
                                            LEFT JOIN partners ON users.user_id = partners.user_id
                                            LEFT JOIN students ON users.user_id = students.user_id
                                            LEFT JOIN images   ON users.image_id = images.image_id
                                            
                                            WHERE events.end_time > @DateTimeNow
                                              AND events.deleted_at IS NULL
                                              AND users.deleted_at IS NULL
                                            """;

                await using MySqlCommand commandAttendees = new MySqlCommand(sqlAttendees, connection);
                commandAttendees.Parameters.AddWithValue("DateTimeNow", DateTime.Now);

                await using DbDataReader readerAttendees = await commandAttendees.ExecuteReaderAsync(cancellationToken);

                while (await readerAttendees.ReadAsync(cancellationToken))
                {
                    int eventId = readerAttendees.GetInt32(readerAttendees.GetOrdinal("event_id"));

                    // 2. Build the attendee as a UserSummary
                    UserSummary attendee = new UserSummary();
                    attendee.Id = readerAttendees.GetInt32(readerAttendees.GetOrdinal("user_id"));
                    attendee.DisplayName = readerAttendees.GetString(readerAttendees.GetOrdinal("display_name"));

                    // 3. Attendee's profile picture (optional, can be NULL)
                    if (readerAttendees.IsDBNull(readerAttendees.GetOrdinal("image_id")))
                    {
                        attendee.ProfileImage = null;
                    }
                    else
                    {
                        Image attendeeImage = new Image();
                        attendeeImage.Id = readerAttendees.GetInt32(readerAttendees.GetOrdinal("image_id"));
                        attendeeImage.FileName = readerAttendees.GetString(readerAttendees.GetOrdinal("file_name"));

                        if (readerAttendees.IsDBNull(readerAttendees.GetOrdinal("alt_text")))
                        {
                            attendeeImage.AltText = string.Empty;
                        }
                        else
                        {
                            attendeeImage.AltText = readerAttendees.GetString(readerAttendees.GetOrdinal("alt_text"));
                        }

                        attendeeImage.Height = readerAttendees.GetInt32(readerAttendees.GetOrdinal("height"));
                        attendeeImage.Width = readerAttendees.GetInt32(readerAttendees.GetOrdinal("width"));

                        attendee.ProfileImage = attendeeImage;
                    }

                    // 4. Find the event and add the attendee to the dictionary
                    if (eventsById.ContainsKey(eventId))
                    {
                        Event matchingEvent = eventsById[eventId];
                        matchingEvent.Attendees.Add(attendee.Id, attendee);
                    }
                    else
                    {
                        // The event wasn't loaded in the first query, so skip this attendee
                    }
                }
                
                // The attendee reader must be closed before the next query runs
                await readerAttendees.CloseAsync(); 
                
                // STEP 5: Load event images and attach them to their events
                const string sqlImages = """
                         SELECT
                         event_images.event_id,
                         images.image_id,
                         images.file_name,
                         images.alt_text,
                         images.height,
                         images.width

                         FROM event_images

                         JOIN events ON event_images.event_id = events.event_id
                         JOIN images ON event_images.image_id = images.image_id

                         WHERE events.end_time > @DateTimeNow AND events.deleted_at IS NULL

                         ORDER BY images.image_id
                         """;
                
                await using MySqlCommand commandImages = new MySqlCommand(sqlImages, connection); 
                commandImages.Parameters.AddWithValue("@DateTimeNow", DateTime.Now);
                
                await using DbDataReader readerImages = await commandImages.ExecuteReaderAsync(cancellationToken);
                
                while (await readerImages.ReadAsync(cancellationToken)) 
                { 
                    // 1. Which event does this image belong to?
                    int eventId = readerImages.GetInt32(readerImages.GetOrdinal("event_id"));

                    // 2. Build the image
                    Image eventImage = new Image(); 
                    eventImage.Id = readerImages.GetInt32(readerImages.GetOrdinal("image_id")); 
                    eventImage.FileName = readerImages.GetString(readerImages.GetOrdinal("file_name"));
                    
                    if (readerImages.IsDBNull(readerImages.GetOrdinal("alt_text"))) 
                    { 
                        eventImage.AltText = string.Empty; 
                    }
                    else 
                    { 
                        eventImage.AltText = readerImages.GetString(readerImages.GetOrdinal("alt_text")); 
                    }
                    
                    eventImage.Height = readerImages.GetInt32(readerImages.GetOrdinal("height")); 
                    eventImage.Width = readerImages.GetInt32(readerImages.GetOrdinal("width"));

                    // 3. Find the event and add the image to it
                    if (eventsById.ContainsKey(eventId)) 
                    { 
                        Event matchingEvent = eventsById[eventId]; 
                        matchingEvent.Images.Add(eventImage); 
                    } 
                }
                
                return new GenericPaginatedResult<Event>
                {
                    Items = allUpcomingEvents,
                    HasMore = hasMore,
                    TotalCount = totalCount,                             
                    PageNumber = paginationOptions.PageNumber,
                    PageSize = paginationOptions.PageSize
                };
            }
            catch (Exception ex)
            {
                throw new Exception("Couldn't load all upcomming events", ex);
            }
        }

        /// Inheritdoc />
        public async Task<bool> Register(int eventId, int userId, CancellationToken cancellationToken)
        {
            await using MySqlConnection connection = await _dbConnect.ConnectAsync(cancellationToken);
            string query = """
                INSERT INTO user_attends_event (user_id, event_id)
                VALUES (@UserId, @EventId)
                """;
            await using MySqlCommand command = new MySqlCommand(query, connection);
            command.Parameters.AddWithValue("@UserId", userId);
            command.Parameters.AddWithValue("@EventId", eventId);
            int rowsAffected = await command.ExecuteNonQueryAsync(cancellationToken);
            return rowsAffected > 0;
        }

        /// Inheritdoc />
        public async Task<bool> Unregister(int eventId, int userId, CancellationToken cancellationToken)
        {
            await using MySqlConnection connection = await _dbConnect.ConnectAsync(cancellationToken);
            string query = """
                DELETE FROM user_attends_event
                WHERE user_id = @UserId AND event_id = @EventId
                """;
            await using MySqlCommand command = new MySqlCommand(query, connection);
            command.Parameters.AddWithValue("@UserId", userId);
            command.Parameters.AddWithValue("@EventId", eventId);
            int rowsAffected = await command.ExecuteNonQueryAsync(cancellationToken);
            return rowsAffected > 0;
        }

        /// <summary>
        /// Retrieves upcoming events created by or attended by the specified profile, capped per group and topped up across both groups up to twice the page size.
        /// </summary>
        /// <param name="profileId">The identifier of the user profile whose created and attended upcoming events are retrieved.</param>
        /// <param name="options">Pagination settings specifying the page number and per-group item cap.</param>
        /// <param name="cancellationToken">A token to monitor for cancellation requests during asynchronous database operations.</param>
        /// <returns>
        /// A <see cref="GenericPaginatedResult{T}"/> containing a single <see cref="ProfileEventsViewModel"/> with populated <see cref="ProfileEventsViewModel.Created"/> and <see cref="ProfileEventsViewModel.Attending"/> lists.
        /// </returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="options"/> is <see langword="null"/>.</exception>
        /// <exception cref="Exception">Thrown when loading profile events from the database fails.</exception>
        public async Task<GenericPaginatedResult<ProfileEventsViewModel>> GetProfileEventsAsync(
                int profileId,
                PaginationOptions options,
                CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(options);

            int pageNumber = Math.Max(1, options.PageNumber);
            int perGroupCap = Math.Max(1, options.PageSize);
            int maxTotal = perGroupCap * 2;

            try
            {
                await using MySqlConnection connection = await _dbConnect.ConnectAsync(cancellationToken);
                DateTime now = DateTime.Now;

                // 1. Fetch up to `perGroupCap` (e.g., 5) upcoming events created by profileId
                List<Event> created = await FetchEventsAsync(
                    connection: connection,
                    profileId: profileId,
                    now: now,
                    onlyCreated: true,
                    excludeIds: [],
                    limit: perGroupCap,
                    offset: (pageNumber - 1) * perGroupCap,
                    cancellationToken: cancellationToken);

                var seenIds = created.Select(e => e.Id).ToHashSet();

                // 2. Fetch up to `perGroupCap` (e.g., 5) upcoming events attended by profileId
                List<Event> attended = await FetchEventsAsync(
                    connection: connection,
                    profileId: profileId,
                    now: now,
                    onlyCreated: false,
                    excludeIds: seenIds,
                    limit: perGroupCap,
                    offset: (pageNumber - 1) * perGroupCap,
                    cancellationToken: cancellationToken);

                foreach (Event ev in attended)
                {
                    seenIds.Add(ev.Id);
                }

                // 3. If total < maxTotal (e.g., < 10), top up from whichever side has more upcoming events
                int remainingSlots = maxTotal - (created.Count + attended.Count);

                if (remainingSlots > 0 && created.Count < perGroupCap)
                {
                    List<Event> extraAttended = await FetchEventsAsync(
                        connection: connection,
                        profileId: profileId,
                        now: now,
                        onlyCreated: false,
                        excludeIds: seenIds,
                        limit: remainingSlots,
                        offset: 0,
                        cancellationToken: cancellationToken);

                    attended.AddRange(extraAttended);
                    foreach (Event ev in extraAttended)
                    {
                        seenIds.Add(ev.Id);
                    }
                }

                remainingSlots = maxTotal - (created.Count + attended.Count);

                if (remainingSlots > 0 && attended.Count < perGroupCap)
                {
                    List<Event> extraCreated = await FetchEventsAsync(
                        connection: connection,
                        profileId: profileId,
                        now: now,
                        onlyCreated: true,
                        excludeIds: seenIds,
                        limit: remainingSlots,
                        offset: 0,
                        cancellationToken: cancellationToken);

                    created.AddRange(extraCreated);
                }

                var viewModel = new ProfileEventsViewModel
                {
                    Created = created,
                    Attending = attended
                };

                return new GenericPaginatedResult<ProfileEventsViewModel>
                {
                    Items = [viewModel],
                    TotalCount = created.Count + attended.Count,
                    HasMore = false,
                    PageNumber = pageNumber,
                    PageSize = perGroupCap
                };
            }
            catch (Exception ex)
            {
                throw new Exception("Couldn't load profile events", ex);
            }
        }

        private async Task<List<Event>> FetchEventsAsync(
            MySqlConnection connection,
            int profileId,
            DateTime now,
            bool onlyCreated,
            HashSet<int> excludeIds,
            int limit,
            int offset,
            CancellationToken cancellationToken)
        {
            if (limit <= 0)
            {
                return [];
            }

            var filterClauses = new List<string>
            {
                "e.end_time > @now",
                "e.deleted_at IS NULL"
            };

            if (onlyCreated)
            {
                filterClauses.Add("e.creator_id = @profileId");
            }
            else
            {
                filterClauses.Add("EXISTS (SELECT 1 FROM user_attends_event uae_filter WHERE uae_filter.event_id = e.event_id AND uae_filter.user_id = @profileId)");
                filterClauses.Add("e.creator_id <> @profileId");
            }

            var excludeParamNames = new List<string>(excludeIds.Count);
            int idx = 0;
            foreach (int id in excludeIds)
            {
                string paramName = $"@ex{idx++}";
                excludeParamNames.Add(paramName);
            }

            if (excludeParamNames.Count > 0)
            {
                filterClauses.Add($"e.event_id NOT IN ({string.Join(", ", excludeParamNames)})");
            }

            string sql = $"""
                SELECT
                    -- Event
                    e.event_id,
                    e.title,
                    e.description,
                    e.start_time,
                    e.end_time,
                    e.is_sponsored,
                    e.created_at,
                    e.updated_at,

                    -- Creator (UserSummary)
                    u.user_id,
                    COALESCE(
                        p.name_of_organization,
                        CONCAT_WS(' ', s.first_name, s.last_name)
                    ) AS creator_display_name,

                    -- Creator profile image
                    img.image_id,
                    img.file_name,
                    img.alt_text,
                    img.height,
                    img.width,

                    -- City
                    c.city_id,
                    c.name AS city_name,
                    c.postal_code,

                    -- Institute
                    i.institute_id,
                    i.name AS institute_name,
                    i.domain_name,

                    -- Field of study
                    f.field_of_study_id,
                    f.name AS field_of_study_name

                FROM events e
                LEFT JOIN cities c ON e.city_id = c.city_id
                LEFT JOIN institutes i ON e.institute_id = i.institute_id
                LEFT JOIN fields_of_study f ON e.field_of_study_id = f.field_of_study_id
                LEFT JOIN users u ON e.creator_id = u.user_id
                LEFT JOIN students s ON u.user_id = s.user_id
                LEFT JOIN partners p ON u.user_id = p.user_id
                LEFT JOIN images img ON u.image_id = img.image_id

                WHERE {string.Join("\n          AND ", filterClauses)}

                ORDER BY e.start_time ASC, e.event_id ASC
                LIMIT @limit OFFSET @offset
                """;

            var events = new List<Event>();
            var eventsById = new Dictionary<int, Event>();

            await using (var command = new MySqlCommand(sql, connection))
            {
                command.Parameters.AddWithValue("@now", now);
                command.Parameters.AddWithValue("@profileId", profileId);
                command.Parameters.AddWithValue("@limit", limit);
                command.Parameters.AddWithValue("@offset", offset);

                int pIdx = 0;
                foreach (int id in excludeIds)
                {
                    command.Parameters.AddWithValue(excludeParamNames[pIdx++], id);
                }

                await using DbDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

                int ordEventId = reader.GetOrdinal("event_id");
                int ordTitle = reader.GetOrdinal("title");
                int ordDescription = reader.GetOrdinal("description");
                int ordStartTime = reader.GetOrdinal("start_time");
                int ordEndTime = reader.GetOrdinal("end_time");
                int ordIsSponsored = reader.GetOrdinal("is_sponsored");
                int ordCreatedAt = reader.GetOrdinal("created_at");
                int ordUpdatedAt = reader.GetOrdinal("updated_at");

                int ordUserId = reader.GetOrdinal("user_id");
                int ordCreatorDisplayName = reader.GetOrdinal("creator_display_name");
                int ordImageId = reader.GetOrdinal("image_id");
                int ordFileName = reader.GetOrdinal("file_name");
                int ordAltText = reader.GetOrdinal("alt_text");
                int ordHeight = reader.GetOrdinal("height");
                int ordWidth = reader.GetOrdinal("width");

                int ordCityId = reader.GetOrdinal("city_id");
                int ordCityName = reader.GetOrdinal("city_name");
                int ordPostalCode = reader.GetOrdinal("postal_code");

                int ordInstituteId = reader.GetOrdinal("institute_id");
                int ordInstituteName = reader.GetOrdinal("institute_name");
                int ordDomainName = reader.GetOrdinal("domain_name");

                int ordFieldOfStudyId = reader.GetOrdinal("field_of_study_id");
                int ordFieldOfStudyName = reader.GetOrdinal("field_of_study_name");

                while (await reader.ReadAsync(cancellationToken))
                {
                    var ev = new Event
                    {
                        Id = reader.GetInt32(ordEventId),
                        Title = reader.GetString(ordTitle),
                        Description = reader.GetString(ordDescription),
                        StartTime = reader.GetDateTime(ordStartTime),
                        EndTime = reader.GetDateTime(ordEndTime),
                        IsSponsored = reader.GetBoolean(ordIsSponsored),
                        CreatedAt = reader.GetDateTime(ordCreatedAt),
                        UpdatedAt = reader.IsDBNull(ordUpdatedAt) ? null : reader.GetDateTime(ordUpdatedAt),
                        City = new City
                        {
                            Id = reader.GetInt32(ordCityId),
                            Name = reader.GetString(ordCityName),
                            PostalCode = reader.GetString(ordPostalCode)
                        },
                        Institute = reader.IsDBNull(ordInstituteId)
                            ? null
                            : new Institute
                            {
                                Id = reader.GetInt32(ordInstituteId),
                                Name = reader.GetString(ordInstituteName),
                                DomainName = reader.GetString(ordDomainName)
                            },
                        FieldOfStudy = reader.IsDBNull(ordFieldOfStudyId)
                            ? null
                            : reader.GetString(ordFieldOfStudyName),
                        Creator = new UserSummary
                        {
                            Id = reader.GetInt32(ordUserId),
                            DisplayName = reader.GetString(ordCreatorDisplayName),
                            ProfileImage = reader.IsDBNull(ordImageId)
                                ? null
                                : new Image
                                {
                                    Id = reader.GetInt32(ordImageId),
                                    FileName = reader.GetString(ordFileName),
                                    AltText = reader.IsDBNull(ordAltText) ? string.Empty : reader.GetString(ordAltText),
                                    Height = reader.GetInt32(ordHeight),
                                    Width = reader.GetInt32(ordWidth)
                                }
                        }
                    };

                    events.Add(ev);
                    eventsById[ev.Id] = ev;
                }
            }

            if (eventsById.Count == 0)
            {
                return events;
            }

            var eventIds = eventsById.Keys.ToList();
            var eventParamNames = new List<string>(eventIds.Count);
            for (int i = 0; i < eventIds.Count; i++)
            {
                eventParamNames.Add($"@eid{i}");
            }
            string inClause = string.Join(", ", eventParamNames);

            // Load attendees for the fetched events
            string sqlAttendees = $"""
                    SELECT
                        uae.event_id,
                        u.user_id,
                        COALESCE(
                            p.name_of_organization,
                            CONCAT_WS(' ', s.first_name, s.last_name)
                        ) AS display_name,
                        img.image_id,
                        img.file_name,
                        img.alt_text,
                        img.height,
                        img.width
                    FROM user_attends_event uae
                    JOIN users u ON uae.user_id = u.user_id
                    LEFT JOIN partners p ON u.user_id = p.user_id
                    LEFT JOIN students s ON u.user_id = s.user_id
                    LEFT JOIN images img ON u.image_id = img.image_id
                    WHERE uae.event_id IN ({inClause})
                      AND u.deleted_at IS NULL
                    """;

            await using (var commandAttendees = new MySqlCommand(sqlAttendees, connection))
            {
                for (int i = 0; i < eventIds.Count; i++)
                {
                    commandAttendees.Parameters.AddWithValue(eventParamNames[i], eventIds[i]);
                }

                await using DbDataReader readerAttendees = await commandAttendees.ExecuteReaderAsync(cancellationToken);
                int ordAttEventId = readerAttendees.GetOrdinal("event_id");
                int ordAttUserId = readerAttendees.GetOrdinal("user_id");
                int ordAttDisplayName = readerAttendees.GetOrdinal("display_name");
                int ordAttImgId = readerAttendees.GetOrdinal("image_id");
                int ordAttFileName = readerAttendees.GetOrdinal("file_name");
                int ordAttAltText = readerAttendees.GetOrdinal("alt_text");
                int ordAttHeight = readerAttendees.GetOrdinal("height");
                int ordAttWidth = readerAttendees.GetOrdinal("width");

                while (await readerAttendees.ReadAsync(cancellationToken))
                {
                    int eventId = readerAttendees.GetInt32(ordAttEventId);
                    if (!eventsById.TryGetValue(eventId, out Event? matchingEvent))
                    {
                        continue;
                    }

                    var attendee = new UserSummary
                    {
                        Id = readerAttendees.GetInt32(ordAttUserId),
                        DisplayName = readerAttendees.GetString(ordAttDisplayName),
                        ProfileImage = readerAttendees.IsDBNull(ordAttImgId)
                            ? null
                            : new Image
                            {
                                Id = readerAttendees.GetInt32(ordAttImgId),
                                FileName = readerAttendees.GetString(ordAttFileName),
                                AltText = readerAttendees.IsDBNull(ordAttAltText) ? string.Empty : readerAttendees.GetString(ordAttAltText),
                                Height = readerAttendees.GetInt32(ordAttHeight),
                                Width = readerAttendees.GetInt32(ordAttWidth)
                            }
                    };

                    matchingEvent.Attendees[attendee.Id] = attendee;
                }
            }

            // Load images for the fetched events
            string sqlImages = $"""
                    SELECT
                        ei.event_id,
                        img.image_id,
                        img.file_name,
                        img.alt_text,
                        img.height,
                        img.width
                    FROM event_images ei
                    JOIN images img ON ei.image_id = img.image_id
                    WHERE ei.event_id IN ({inClause})
                    ORDER BY img.image_id
                    """;

            await using (var commandImages = new MySqlCommand(sqlImages, connection))
            {
                for (int i = 0; i < eventIds.Count; i++)
                {
                    commandImages.Parameters.AddWithValue(eventParamNames[i], eventIds[i]);
                }

                await using DbDataReader readerImages = await commandImages.ExecuteReaderAsync(cancellationToken);
                int ordImgEventId = readerImages.GetOrdinal("event_id");
                int ordImgId = readerImages.GetOrdinal("image_id");
                int ordImgFileName = readerImages.GetOrdinal("file_name");
                int ordImgAltText = readerImages.GetOrdinal("alt_text");
                int ordImgHeight = readerImages.GetOrdinal("height");
                int ordImgWidth = readerImages.GetOrdinal("width");

                while (await readerImages.ReadAsync(cancellationToken))
                {
                    int eventId = readerImages.GetInt32(ordImgEventId);
                    if (!eventsById.TryGetValue(eventId, out Event? matchingEvent))
                    {
                        continue;
                    }

                    matchingEvent.Images.Add(new Image
                    {
                        Id = readerImages.GetInt32(ordImgId),
                        FileName = readerImages.GetString(ordImgFileName),
                        AltText = readerImages.IsDBNull(ordImgAltText) ? string.Empty : readerImages.GetString(ordImgAltText),
                        Height = readerImages.GetInt32(ordImgHeight),
                        Width = readerImages.GetInt32(ordImgWidth)
                    });
                }
            }

            return events;
        }
    }
    
}
