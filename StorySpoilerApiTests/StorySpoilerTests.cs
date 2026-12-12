using System.Net;
using System.Text.Json;
using RestSharp;
using RestSharp.Authenticators;
using StorySpoilerApiTests.DTO;

namespace StorySpoilerApiTests
{
    [TestFixture]
    public class StorySpoilerTests
    {
        private RestClient _client = null!;
        private static string? _storyId;
        private const string BaseUrl = "http://144.91.123.158:100/api";
        private const string UserName = "gKirev";
        private const string Password = "Georgi89";

        [OneTimeSetUp]
        public void Setup()
        {
            var authClient = new RestClient(BaseUrl);
            var loginRequest = new RestRequest("/User/Authentication", Method.Post);
            loginRequest.AddJsonBody(new { userName = UserName, password = Password });

            var loginResponse = authClient.Execute(loginRequest);

            Assert.That(loginResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK),
                "Authentication failed. Ensure the user exists and credentials are correct.");

            using var loginJson = JsonDocument.Parse(loginResponse.Content!);
            var accessToken = loginJson.RootElement.GetProperty("accessToken").GetString();

            Assert.That(accessToken, Is.Not.Null.And.Not.Empty, "Access token was not returned.");

            var options = new RestClientOptions(BaseUrl)
            {
                Authenticator = new JwtAuthenticator(accessToken!)
            };

            _client = new RestClient(options);
        }

        [OneTimeTearDown]
        public void TearDown()
        {
            _client?.Dispose();
        }

        [Test, Order(1)]
        public void CreateStory_WithRequiredFields_ShouldReturnCreated()
        {
            var story = new StoryDTO
            {
                Title = "The Hidden Kingdom",
                Description = "A spoiler about a secret kingdom discovered by accident.",
                Url = ""
            };

            var request = new RestRequest("/Story/Create", Method.Post);
            request.AddJsonBody(story);

            var response = _client.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created),
                "Expected status code 201 Created.");

            var responseBody = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content!);

            Assert.That(responseBody, Is.Not.Null);
            Assert.That(responseBody!.StoryId, Is.Not.Null.And.Not.Empty,
                "StoryId should be returned in the response.");
            Assert.That(responseBody.Msg, Is.EqualTo("Successfully created!"),
                "Response message should indicate the story was successfully created.");

            _storyId = responseBody.StoryId;
        }

        [Test, Order(2)]
        public void EditStory_WithValidData_ShouldReturnOk()
        {
            Assert.That(_storyId, Is.Not.Null.And.Not.Empty,
                "StoryId from the creation test is required.");

            var editedStory = new StoryDTO
            {
                Title = "The Hidden Kingdom - Edited",
                Description = "An updated spoiler about the secret kingdom and its fate.",
                Url = ""
            };

            var request = new RestRequest($"/Story/Edit/{_storyId}", Method.Put);
            request.AddJsonBody(editedStory);

            var response = _client.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK),
                "Expected status code 200 OK.");

            var responseBody = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content!);

            Assert.That(responseBody, Is.Not.Null);
            Assert.That(responseBody!.Msg, Is.EqualTo("Successfully edited"),
                "Response message should indicate the story was successfully edited.");
        }

        [Test, Order(3)]
        public void GetAllStories_ShouldReturnNonEmptyArray()
        {
            var request = new RestRequest("/Story/All", Method.Get);

            var response = _client.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK),
                "Expected status code 200 OK.");

            using var json = JsonDocument.Parse(response.Content!);

            Assert.That(json.RootElement.ValueKind, Is.EqualTo(JsonValueKind.Array),
                "Response should contain an array of stories.");
            Assert.That(json.RootElement.GetArrayLength(), Is.GreaterThan(0),
                "Response should contain a non-empty array.");
        }

        [Test, Order(4)]
        public void DeleteStory_WithValidId_ShouldReturnOk()
        {
            Assert.That(_storyId, Is.Not.Null.And.Not.Empty,
                "StoryId from the creation test is required.");

            var request = new RestRequest($"/Story/Delete/{_storyId}", Method.Delete);

            var response = _client.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK),
                "Expected status code 200 OK.");

            var responseBody = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content!);

            Assert.That(responseBody, Is.Not.Null);
            Assert.That(responseBody!.Msg, Is.EqualTo("Deleted successfully!"),
                "Response message should indicate the story was deleted successfully.");
        }

        [Test, Order(5)]
        public void CreateStory_WithoutRequiredFields_ShouldReturnBadRequest()
        {
            var incompleteStory = new { };

            var request = new RestRequest("/Story/Create", Method.Post);
            request.AddJsonBody(incompleteStory);

            var response = _client.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest),
                "Expected status code 400 Bad Request.");
        }

        [Test, Order(6)]
        public void EditStory_WithNonExistingId_ShouldReturnNotFound()
        {
            var nonExistingId = "00000000-0000-0000-0000-000000000000";
            var editedStory = new StoryDTO
            {
                Title = "Non-existing story",
                Description = "Trying to edit a story that does not exist.",
                Url = ""
            };

            var request = new RestRequest($"/Story/Edit/{nonExistingId}", Method.Put);
            request.AddJsonBody(editedStory);

            var response = _client.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound),
                "Expected status code 404 Not Found.");

            var responseBody = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content!);

            Assert.That(responseBody, Is.Not.Null);
            Assert.That(responseBody!.Msg, Is.Not.Null.And.Not.Empty);
            Assert.That(responseBody.Msg, Does.Contain("No spoilers"),
                "Response message should indicate that no spoilers were found.");
        }

        [Test, Order(7)]
        public void DeleteStory_WithNonExistingId_ShouldReturnBadRequest()
        {
            var nonExistingId = "00000000-0000-0000-0000-000000000000";

            var request = new RestRequest($"/Story/Delete/{nonExistingId}", Method.Delete);

            var response = _client.Execute(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest),
                "Expected status code 400 Bad Request.");

            var responseBody = JsonSerializer.Deserialize<ApiResponseDTO>(response.Content!);

            Assert.That(responseBody, Is.Not.Null);
            Assert.That(responseBody!.Msg, Is.Not.Null.And.Not.Empty);
            Assert.That(responseBody.Msg, Does.Contain("Unable to delete this story spoiler!"),
                "Response message should indicate the story spoiler cannot be deleted.");
        }
    }
}

