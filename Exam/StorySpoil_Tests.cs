using System.Net;
using RestSharp;
using RestSharp.Authenticators;
using System.Text.Json;
using Exam.DTOs;





namespace StorySpoil
{
    public class Tests
    {

        private const string BaseUrl = "http://144.91.123.158:100";
        private const string UserName = "JustSomebody_94";
        private const string Password = "1234567890*";

        private static RestClient client;
        private static string? lastCreatedStoryId;

        [OneTimeSetUp]
        public async Task Authenticate()
        {
            var loginClient = new RestClient(BaseUrl);
            var loginRequest = new RestRequest("/api/User/Authentication", Method.Post);
            loginRequest.AddJsonBody(new
            {
                userName = UserName,
                password = Password,
            });
            RestResponse loginResponse = await loginClient.ExecuteAsync(loginRequest);

            Assert.That(loginResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK), "Authentication failed");
            Assert.That(loginResponse.Content, Is.Not.Null.And.Not.Empty, "Authentication response data is null or empty");

            using JsonDocument document = JsonDocument.Parse(loginResponse.Content);
            string token = document.RootElement.GetProperty("accessToken").GetString();

            Assert.That(token, Is.Not.Null.And.Not.Empty, "Access token is null or empty");


            client = new RestClient(new RestClientOptions(BaseUrl)
            {
                Authenticator = new JwtAuthenticator(token)
            });
        }


        [Order(1)]
        [Test]
        public void UserCanCreateNewStory_ShouldReturnSuccess()
        {
            var newStory = new StoryDTO
            {
                Title = "New Story",
                Description = "This is a new story.",
                Url = ""
            };

            var request = new RestRequest("/api/Story/Create", Method.Post);
            request.AddJsonBody(newStory);
            var response = client.Execute(request);

            var apiResponse = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created), "Story creation failed");
            Assert.That(apiResponse.StoryId, Is.Not.Null.And.Not.Empty, "Story ID is null or empty");
            Assert.That(apiResponse.Msg, Is.EqualTo("Successfully created!"), "Unexpected response message");

            lastCreatedStoryId = apiResponse.StoryId;
        }

        [Order(2)]
        [Test]
        public void UserCanEditStory_ShouldReturnSuccess()
        {
            
            var editedStory = new StoryDTO
            {
                Title = "Edited Story",
                Description = "This is an edited story.",
                Url = ""
            };

            var request = new RestRequest($"/api/Story/Edit/{lastCreatedStoryId}", Method.Put);
            request.AddJsonBody(editedStory);
            var response = client.Execute(request);

            var apiResponse = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), "Story editing failed");
            Assert.That(apiResponse.Msg, Is.EqualTo("Successfully edited"), "Unexpected response message");


        }

        [Order(3)]
        [Test]
        public void UserCanSeeAllStorySpoilers_ShouldReturnSuccess()
        {
            var request = new RestRequest("/api/Story/All", Method.Get);
            var response = client.Execute(request);

            var apiResponse = JsonSerializer.Deserialize<List<StoryDTO>>(response.Content);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), "Failed to retrieve story spoilers");
            Assert.That(apiResponse, Is.Not.Null.And.Not.Empty, "No story spoilers found");
        }

        [Order(4)]
        [Test]
        public void UserCanDeleteStory_ShouldReturnSuccess()
        {
            var request = new RestRequest($"/api/Story/Delete/{lastCreatedStoryId}", Method.Delete);
            var response = client.Execute(request);

            var apiResponse = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), "Story deletion failed");
            Assert.That(apiResponse.Msg, Is.EqualTo("Deleted successfully!"), "Unexpected response message");
        }

        [Order(5)]
        [Test]
        public void UserCanNotCreateStorySpoilerWithoutRequiredFields_ShouldReturnBadRequest()
        {
            var newStory = new StoryDTO
            {
                Title = "",
                Description = "",
                Url = ""
            };

            var request = new RestRequest("/api/Story/Create", Method.Post);
            request.AddJsonBody(newStory);
            var response = client.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), "Expected bad request for story without title");
        }

        [Order(6)]
        [Test]
        public void UserCanNotEditStoryWithInvalidId_ShouldReturnNotFound()
        {
            string invalidStoryId = "invalid-id";
            var nonExistingStory = new StoryDTO
            {
                Title = "Non-existing Story",
                Description = "This is a non-existing story.",
                Url = ""
            };

            var request = new RestRequest($"/api/Story/Edit/{invalidStoryId}", Method.Put);
            request.AddJsonBody(nonExistingStory);
            var response = client.Execute(request);

            var apiResponse = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound), "Expected not found for editing story with invalid ID");
            Assert.That(apiResponse.Msg, Is.EqualTo("No spoilers..."), "Unexpected response message for invalid story ID");
        }  

        [Order(7)]
        [Test]

        public void UserCanNotDeleteStorySpoilerWithInvalidId_ShouldReturnBadRequest()
        {
            string invalidStoryId = "invalid-id";
            var request = new RestRequest($"/api/Story/Delete/{invalidStoryId}", Method.Delete);
            var response = client.Execute(request);

            var apiResponse = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), "Expected bad request for deleting story with invalid ID");
            Assert.That(apiResponse.Msg, Is.EqualTo("Unable to delete this story spoiler!"), "Unexpected response message for invalid story ID");
        }

        [OneTimeTearDown]
        public void DisposeClient()
        {
            client?.Dispose();
        }
    }
}

