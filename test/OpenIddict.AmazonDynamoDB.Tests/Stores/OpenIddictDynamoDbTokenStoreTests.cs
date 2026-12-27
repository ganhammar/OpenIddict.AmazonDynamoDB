using System.Collections.Immutable;
using System.Text.Json;
using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.DataModel;
using Microsoft.Extensions.DependencyInjection;
using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace OpenIddict.AmazonDynamoDB.Tests;

[Collection(Constants.DatabaseCollection)]
public class OpenIddictDynamoDbTokenStoreTests(DatabaseFixture fixture)
{
  public readonly IAmazonDynamoDB _client = fixture.Client;

  [Fact]
  public void Should_ThrowArgumentNullException_When_OptionsIsNotSet()
  {
    // Arrange, Act & Assert
    var exception = Assert.Throws<ArgumentNullException>(() =>
      new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(null!));

    Assert.Equal("optionsMonitor", exception.ParamName);
  }

  [Fact]
  public void Should_ThrowArgumentNullException_When_DatabaseIsNotSet()
  {
    // Arrange, Act & Assert
    var exception = Assert.Throws<ArgumentNullException>(() =>
      new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(TestUtils.GetOptions(new())));

    Assert.Equal("options.Database", exception.ParamName);
  }

  [Fact]
  public async Task Should_GetDatabaseFromServiceProvider_When_DatabaseIsNullInOptions()
  {
    // Arrange
    var context = new DynamoDBContextBuilder()
      .WithDynamoDBClient(() => _client)
      .Build();
    var options = TestUtils.GetOptions(new());
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options, _client);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options, _client);

    // Act
    var token = new OpenIddictDynamoDbToken();
    await tokenStore.CreateAsync(token, CancellationToken.None);

    // Assert
    var databaseToken = await context.LoadAsync<OpenIddictDynamoDbToken>(token.PartitionKey, token.SortKey);
    Assert.NotNull(databaseToken);
  }

  [Fact]
  public async Task Should_ThrowNotSupported_When_TryingToCountBasedOnLinq()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<NotSupportedException>(async () =>
      await tokenStore.CountAsync<int>(default!, CancellationToken.None));
  }

  [Fact]
  public async Task Should_ThrowNotSupported_When_TryingToListBasedOnLinq()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    Assert.Throws<NotSupportedException>(() =>
      tokenStore.ListAsync<int, int>(default!, default, CancellationToken.None));
  }

  [Fact]
  public async Task Should_ThrowNotSupported_When_TryingToGetBasedOnLinq()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<NotSupportedException>(async () =>
      await tokenStore.GetAsync<int, int>(default!, default!, CancellationToken.None));
  }

  [Fact]
  public async Task Should_ReturnOne_When_CountingTokensAfterCreatingOne()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var token = new OpenIddictDynamoDbToken();
    await tokenStore.CreateAsync(token, CancellationToken.None);

    // Act
    var count = await tokenStore.CountAsync(CancellationToken.None);

    // Assert
    Assert.True(count >= 1);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToCreateTokenThatIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
      await tokenStore.CreateAsync(default!, CancellationToken.None));
    Assert.Equal("token", exception.ParamName);
  }

  [Fact]
  public async Task Should_CreateToken_When_TokenIsValid()
  {
    // Arrange
    var context = new DynamoDBContextBuilder()
      .WithDynamoDBClient(() => _client)
      .Build();
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var token = new OpenIddictDynamoDbToken
    {
      Subject = Guid.NewGuid().ToString(),
    };

    // Act
    await tokenStore.CreateAsync(token, CancellationToken.None);

    // Assert
    var databaseToken = await context.LoadAsync<OpenIddictDynamoDbToken>(token.PartitionKey, token.SortKey);
    Assert.NotNull(databaseToken);
    Assert.Equal(token.Subject, databaseToken.Subject);
    Assert.Null(token.TTL);
  }

  [Fact]
  public async Task Should_CreateTokenWithTTL_When_TokenHasAnExpirationDate()
  {
    // Arrange
    var context = new DynamoDBContextBuilder()
      .WithDynamoDBClient(() => _client)
      .Build();
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var token = new OpenIddictDynamoDbToken
    {
      Subject = Guid.NewGuid().ToString(),
      ExpirationDate = DateTime.UtcNow.AddHours(1),
    };

    // Act
    await tokenStore.CreateAsync(token, CancellationToken.None);

    // Assert
    var databaseToken = await context.LoadAsync<OpenIddictDynamoDbToken>(token.PartitionKey, token.SortKey);
    Assert.NotNull(databaseToken);
    Assert.Equal(token.Subject, databaseToken.Subject);
    Assert.Equal(token.TTL, token.ExpirationDate);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToDeleteTokenThatIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
      await tokenStore.DeleteAsync(default!, CancellationToken.None));
    Assert.Equal("token", exception.ParamName);
  }

  [Fact]
  public async Task Should_DeleteToken_When_TokenIsValid()
  {
    // Arrange
    var context = new DynamoDBContextBuilder()
      .WithDynamoDBClient(() => _client)
      .Build();
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var token = new OpenIddictDynamoDbToken();
    await tokenStore.CreateAsync(token, CancellationToken.None);

    // Act
    await tokenStore.DeleteAsync(token, CancellationToken.None);

    // Assert
    var databaseToken = await context.LoadAsync<OpenIddictDynamoDbToken>(token.PartitionKey, token.SortKey);
    Assert.Null(databaseToken);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToGetPropertiesAndTokenIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
      await tokenStore.GetPropertiesAsync(default!, CancellationToken.None));
    Assert.Equal("token", exception.ParamName);
  }

  [Fact]
  public async Task Should_ReturnEmptyDictionary_When_PropertiesIsNull()
  {
    // Arrange
    var context = new DynamoDBContextBuilder()
      .WithDynamoDBClient(() => _client)
      .Build();
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var token = new OpenIddictDynamoDbToken();
    await tokenStore.CreateAsync(token, CancellationToken.None);

    // Act
    var properties = await tokenStore.GetPropertiesAsync(
      token,
      CancellationToken.None);

    // Assert
    Assert.Empty(properties);
  }

  [Fact]
  public async Task Should_ReturnNonEmptyDictionary_When_PropertiesExists()
  {
    // Arrange
    var context = new DynamoDBContextBuilder()
      .WithDynamoDBClient(() => _client)
      .Build();
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var token = new OpenIddictDynamoDbToken
    {
      Properties = "{ \"Test\": { \"Something\": true }, \"Testing\": { \"Something\": true }, \"Testicles\": { \"Something\": true } }",
    };
    await tokenStore.CreateAsync(token, CancellationToken.None);

    // Act
    var properties = await tokenStore.GetPropertiesAsync(
      token,
      CancellationToken.None);

    // Assert
    Assert.NotNull(properties);
    Assert.Equal(3, properties.Count);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToGetIdAndTokenIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
    {
      await tokenStore.GetIdAsync(default!, CancellationToken.None);
    });
    Assert.Equal("token", exception.ParamName);
  }

  [Fact]
  public async Task Should_ReturnId_When_TokenIsValid()
  {
    // Arrange
    var context = new DynamoDBContextBuilder()
      .WithDynamoDBClient(() => _client)
      .Build();
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var token = new OpenIddictDynamoDbToken
    {
      Id = Guid.NewGuid().ToString(),
    };
    await tokenStore.CreateAsync(token, CancellationToken.None);

    // Act
    var id = await tokenStore.GetIdAsync(token, CancellationToken.None);

    // Assert
    Assert.NotNull(id);
    Assert.Equal(token.Id, id);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToGetAuthorizationIdAndTokenIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
    {
      await tokenStore.GetAuthorizationIdAsync(default!, CancellationToken.None);
    });
    Assert.Equal("token", exception.ParamName);
  }

  [Fact]
  public async Task Should_ReturnAuthorizationId_When_TokenIsValid()
  {
    // Arrange
    var context = new DynamoDBContextBuilder()
      .WithDynamoDBClient(() => _client)
      .Build();
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var token = new OpenIddictDynamoDbToken
    {
      AuthorizationId = Guid.NewGuid().ToString(),
    };
    await tokenStore.CreateAsync(token, CancellationToken.None);

    // Act
    var authorizationId = await tokenStore.GetAuthorizationIdAsync(token, CancellationToken.None);

    // Assert
    Assert.NotNull(authorizationId);
    Assert.Equal(token.AuthorizationId, authorizationId);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToGetCreationDateAndTokenIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
    {
      await tokenStore.GetCreationDateAsync(default!, CancellationToken.None);
    });
    Assert.Equal("token", exception.ParamName);
  }

  [Fact]
  public async Task Should_ReturnCreationDate_When_TokenIsValid()
  {
    // Arrange
    var context = new DynamoDBContextBuilder()
      .WithDynamoDBClient(() => _client)
      .Build();
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var token = new OpenIddictDynamoDbToken
    {
      CreationDate = DateTime.UtcNow,
    };
    await tokenStore.CreateAsync(token, CancellationToken.None);

    // Act
    var creationDate = await tokenStore.GetCreationDateAsync(token, CancellationToken.None);

    // Assert
    Assert.NotNull(creationDate);
    Assert.Equal(token.CreationDate, creationDate);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToGetExpirationDateAndTokenIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
    {
      await tokenStore.GetExpirationDateAsync(default!, CancellationToken.None);
    });
    Assert.Equal("token", exception.ParamName);
  }

  [Fact]
  public async Task Should_ReturnExpirationDate_When_TokenIsValid()
  {
    // Arrange
    var context = new DynamoDBContextBuilder()
      .WithDynamoDBClient(() => _client)
      .Build();
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var token = new OpenIddictDynamoDbToken
    {
      ExpirationDate = DateTime.UtcNow,
    };
    await tokenStore.CreateAsync(token, CancellationToken.None);

    // Act
    var expirationDate = await tokenStore.GetExpirationDateAsync(token, CancellationToken.None);

    // Assert
    Assert.NotNull(expirationDate);
    Assert.Equal(token.ExpirationDate, expirationDate);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToGetPayloadAndTokenIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
    {
      await tokenStore.GetPayloadAsync(default!, CancellationToken.None);
    });
    Assert.Equal("token", exception.ParamName);
  }

  [Fact]
  public async Task Should_ReturnPayload_When_TokenIsValid()
  {
    // Arrange
    var context = new DynamoDBContextBuilder()
      .WithDynamoDBClient(() => _client)
      .Build();
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var token = new OpenIddictDynamoDbToken
    {
      Payload = Guid.NewGuid().ToString(),
    };
    await tokenStore.CreateAsync(token, CancellationToken.None);

    // Act
    var expirationDate = await tokenStore.GetPayloadAsync(token, CancellationToken.None);

    // Assert
    Assert.NotNull(expirationDate);
    Assert.Equal(token.Payload, expirationDate);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToGetRedemptionDateAndTokenIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
    {
      await tokenStore.GetRedemptionDateAsync(default!, CancellationToken.None);
    });
    Assert.Equal("token", exception.ParamName);
  }

  [Fact]
  public async Task Should_ReturnRedemptionDate_When_TokenIsValid()
  {
    // Arrange
    var context = new DynamoDBContextBuilder()
      .WithDynamoDBClient(() => _client)
      .Build();
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var token = new OpenIddictDynamoDbToken
    {
      RedemptionDate = DateTime.UtcNow,
    };
    await tokenStore.CreateAsync(token, CancellationToken.None);

    // Act
    var redemptionDate = await tokenStore.GetRedemptionDateAsync(token, CancellationToken.None);

    // Assert
    Assert.NotNull(redemptionDate);
    Assert.Equal(token.RedemptionDate, redemptionDate);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToGetReferenceIdAndTokenIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
    {
      await tokenStore.GetReferenceIdAsync(default!, CancellationToken.None);
    });
    Assert.Equal("token", exception.ParamName);
  }

  [Fact]
  public async Task Should_ReturnReferenceId_When_TokenIsValid()
  {
    // Arrange
    var context = new DynamoDBContextBuilder()
      .WithDynamoDBClient(() => _client)
      .Build();
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var token = new OpenIddictDynamoDbToken
    {
      ReferenceId = Guid.NewGuid().ToString(),
    };
    await tokenStore.CreateAsync(token, CancellationToken.None);

    // Act
    var referenceId = await tokenStore.GetReferenceIdAsync(token, CancellationToken.None);

    // Assert
    Assert.NotNull(referenceId);
    Assert.Equal(token.ReferenceId, referenceId);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToGetApplicationIdAndTokenIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
    {
      await tokenStore.GetApplicationIdAsync(default!, CancellationToken.None);
    });
    Assert.Equal("token", exception.ParamName);
  }

  [Fact]
  public async Task Should_ReturnApplicationId_When_TokenIsValid()
  {
    // Arrange
    var context = new DynamoDBContextBuilder()
      .WithDynamoDBClient(() => _client)
      .Build();
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var token = new OpenIddictDynamoDbToken
    {
      ApplicationId = Guid.NewGuid().ToString(),
    };
    await tokenStore.CreateAsync(token, CancellationToken.None);

    // Act
    var referenceId = await tokenStore.GetApplicationIdAsync(token, CancellationToken.None);

    // Assert
    Assert.NotNull(referenceId);
    Assert.Equal(token.ApplicationId, referenceId);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToGetStatusAndTokenIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
    {
      await tokenStore.GetStatusAsync(default!, CancellationToken.None);
    });
    Assert.Equal("token", exception.ParamName);
  }

  [Fact]
  public async Task Should_ReturnStatus_When_TokenIsValid()
  {
    // Arrange
    var context = new DynamoDBContextBuilder()
      .WithDynamoDBClient(() => _client)
      .Build();
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var token = new OpenIddictDynamoDbToken
    {
      Status = Guid.NewGuid().ToString(),
    };
    await tokenStore.CreateAsync(token, CancellationToken.None);

    // Act
    var status = await tokenStore.GetStatusAsync(token, CancellationToken.None);

    // Assert
    Assert.NotNull(status);
    Assert.Equal(token.Status, status);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToGetSubjectAndTokenIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
    {
      await tokenStore.GetSubjectAsync(default!, CancellationToken.None);
    });
    Assert.Equal("token", exception.ParamName);
  }

  [Fact]
  public async Task Should_ReturnSubject_When_TokenIsValid()
  {
    // Arrange
    var context = new DynamoDBContextBuilder()
      .WithDynamoDBClient(() => _client)
      .Build();
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var token = new OpenIddictDynamoDbToken
    {
      Subject = Guid.NewGuid().ToString(),
    };
    await tokenStore.CreateAsync(token, CancellationToken.None);

    // Act
    var subject = await tokenStore.GetSubjectAsync(token, CancellationToken.None);

    // Assert
    Assert.NotNull(subject);
    Assert.Equal(token.Subject, subject);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToGetTypeAndTokenIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
    {
      await tokenStore.GetTypeAsync(default!, CancellationToken.None);
    });
    Assert.Equal("token", exception.ParamName);
  }

  [Fact]
  public async Task Should_ReturnType_When_TokenIsValid()
  {
    // Arrange
    var context = new DynamoDBContextBuilder()
      .WithDynamoDBClient(() => _client)
      .Build();
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var token = new OpenIddictDynamoDbToken
    {
      Type = Guid.NewGuid().ToString(),
    };
    await tokenStore.CreateAsync(token, CancellationToken.None);

    // Act
    var type = await tokenStore.GetTypeAsync(token, CancellationToken.None);

    // Assert
    Assert.NotNull(type);
    Assert.Equal(token.Type, type);
  }

  [Fact]
  public async Task Should_ReturnNewToken_When_CallingInstantiate()
  {
    // Arrange
    var context = new DynamoDBContextBuilder()
      .WithDynamoDBClient(() => _client)
      .Build();
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act
    var token = await tokenStore.InstantiateAsync(CancellationToken.None);

    // Assert
    Assert.IsType<OpenIddictDynamoDbToken>(token);
  }

  [Fact]
  public async Task Should_OnlyListTokens_When_TableContainsOtherItems()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    await tokenStore.CreateAsync(new OpenIddictDynamoDbToken(), CancellationToken.None);
    await tokenStore.CreateAsync(new OpenIddictDynamoDbToken(), CancellationToken.None);
    await tokenStore.CreateAsync(new OpenIddictDynamoDbToken(), CancellationToken.None);
    await new OpenIddictDynamoDbApplicationStore<OpenIddictDynamoDbApplication>(options).CreateAsync(new()
    {
      RedirectUris = ["https://example.com/callback"],
    }, CancellationToken.None);

    // Act
    var items = await TestUtils.ToListAsync(tokenStore.ListAsync(default, default, CancellationToken.None));
    var page = await TestUtils.ToListAsync(tokenStore.ListAsync(3, default, CancellationToken.None));

    // Assert
    Assert.Equal(await TestUtils.CountItemsAsync(_client, "TOKEN#", "#TOKEN#"), items.Count);
    Assert.Equal(3, page.Count);
    Assert.All(page, x => Assert.Contains(items, y => y.Id == x.Id));
  }

  [Fact]
  public async Task Should_ListEveryToken_When_ItemCountOfTableIsOutdated()
  {
    // Arrange, DynamoDB only updates the item count of a table about every six hours
    var client = new RecordingDynamoDbClient();
    var recorder = client;
    recorder.OnResponse = response =>
    {
      if (response is Amazon.DynamoDBv2.Model.DescribeTableResponse describeTableResponse)
      {
        describeTableResponse.Table.ItemCount = 0;
      }
    };
    var options = TestUtils.GetOptions(new() { Database = client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    await tokenStore.CreateAsync(new OpenIddictDynamoDbToken(), CancellationToken.None);
    await tokenStore.CreateAsync(new OpenIddictDynamoDbToken(), CancellationToken.None);
    await tokenStore.CreateAsync(new OpenIddictDynamoDbToken(), CancellationToken.None);

    // Act
    var items = await TestUtils.ToListAsync(tokenStore.ListAsync(default, default, CancellationToken.None));

    // Assert
    Assert.Equal(await TestUtils.CountItemsAsync(_client, "TOKEN#", "#TOKEN#"), items.Count);
  }

  [Fact]
  public async Task Should_UseConsistentRead_When_FindingTokenById()
  {
    // Arrange, the concurrency token of a stale item would make the next update fail
    var client = new RecordingDynamoDbClient();
    var recorder = client;
    var options = TestUtils.GetOptions(new() { Database = client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var item = new OpenIddictDynamoDbToken();
    await tokenStore.CreateAsync(item, CancellationToken.None);
    recorder.Requests.Clear();

    // Act
    var found = await tokenStore.FindByIdAsync(item.Id, CancellationToken.None);

    // Assert
    Assert.NotNull(found);
    var reads = recorder.Requests
      .Where(x => x is Amazon.DynamoDBv2.Model.GetItemRequest or Amazon.DynamoDBv2.Model.QueryRequest)
      .ToList();
    Assert.NotEmpty(reads);
    Assert.All(reads, x => Assert.True(x switch
    {
      Amazon.DynamoDBv2.Model.GetItemRequest getItem => getItem.ConsistentRead,
      Amazon.DynamoDBv2.Model.QueryRequest query => query.ConsistentRead,
      _ => false,
    }));
  }

  [Fact]
  public async Task Should_ReturnList_When_ListingTokens()
  {
    // Arrange
    var context = new DynamoDBContextBuilder()
      .WithDynamoDBClient(() => _client)
      .Build();
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    var tokenCount = 10;
    var tokenIds = new List<string>();
    foreach (var index in Enumerable.Range(0, tokenCount))
    {
      var token = new OpenIddictDynamoDbToken
      {
        Subject = index.ToString(),
      };
      await tokenStore.CreateAsync(token, CancellationToken.None);
      tokenIds.Add(token.Id);
    }

    // Act
    var tokens = tokenStore.ListAsync(default, default, CancellationToken.None);

    // Assert
    var matchedTokens = new List<OpenIddictDynamoDbToken>();
    await foreach (var token in tokens)
    {
      matchedTokens.Add(token);
    }
    Assert.True(matchedTokens.Count >= tokenCount);
    Assert.False(tokenIds.Except(matchedTokens.Select(x => x.Id)).Any());
  }

  [Fact]
  public async Task Should_ReturnFirstFive_When_ListingTokensWithCount()
  {
    // Arrange
    var context = new DynamoDBContextBuilder()
      .WithDynamoDBClient(() => _client)
      .Build();
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    foreach (var index in Enumerable.Range(0, 10))
    {
      await tokenStore.CreateAsync(new OpenIddictDynamoDbToken
      {
        Subject = index.ToString(),
      }, CancellationToken.None);
    }

    // Act
    var expectedCount = 5;
    var tokens = tokenStore.ListAsync(expectedCount, default, CancellationToken.None);

    // Assert
    var matchedTokens = new List<OpenIddictDynamoDbToken>();
    await foreach (var token in tokens)
    {
      matchedTokens.Add(token);
    }
    Assert.Equal(expectedCount, matchedTokens.Count);
  }

  [Fact]
  public async Task Should_ReturnLastFive_When_ListingTokensWithCountAndOffset()
  {
    // Arrange
    var context = new DynamoDBContextBuilder()
      .WithDynamoDBClient(() => _client)
      .Build();
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    foreach (var index in Enumerable.Range(0, 10))
    {
      await tokenStore.CreateAsync(new OpenIddictDynamoDbToken
      {
        Subject = index.ToString(),
      }, CancellationToken.None);
    }

    // Act
    var expectedCount = 5;

    // Need to fetch first page to be able to fetch second
    var first = tokenStore.ListAsync(expectedCount, default, CancellationToken.None);
    var firstTokens = new List<OpenIddictDynamoDbToken>();
    await foreach (var token in first)
    {
      firstTokens.Add(token);
    }

    var tokens = tokenStore.ListAsync(expectedCount, expectedCount, CancellationToken.None);

    // Assert
    var matchedTokens = new List<OpenIddictDynamoDbToken>();
    await foreach (var token in tokens)
    {
      matchedTokens.Add(token);
    }
    Assert.Equal(expectedCount, matchedTokens.Count);
    Assert.Empty(firstTokens.Select(x => x.Id).Intersect(matchedTokens.Select(x => x.Id)));
  }

  [Fact]
  public async Task Should_ThrowNotSupported_When_TryingToFetchWithOffsetWithoutFirstFetchingPreviousPages()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    Assert.Throws<NotSupportedException>(() =>
      tokenStore.ListAsync(5, 5, CancellationToken.None));
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToSetPropertiesAndTokenIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
      await tokenStore.SetPropertiesAsync(default!, default!, CancellationToken.None));
    Assert.Equal("token", exception.ParamName);
  }

  [Fact]
  public async Task Should_SetNull_When_SetEmptyListAsProperties()
  {
    // Arrange
    var context = new DynamoDBContextBuilder()
      .WithDynamoDBClient(() => _client)
      .Build();
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var token = new OpenIddictDynamoDbToken();
    await tokenStore.CreateAsync(token, CancellationToken.None);

    // Act
    await tokenStore.SetPropertiesAsync(
      token,
      default!,
      CancellationToken.None);

    // Assert
    Assert.Null(token.Properties);
  }

  [Fact]
  public async Task Should_SetProperties_When_SettingProperties()
  {
    // Arrange
    var context = new DynamoDBContextBuilder()
      .WithDynamoDBClient(() => _client)
      .Build();
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var token = new OpenIddictDynamoDbToken();
    await tokenStore.CreateAsync(token, CancellationToken.None);

    // Act
    var properties = new Dictionary<string, JsonElement>
    {
      { "Test", JsonDocument.Parse("{ \"Test\": true }").RootElement },
      { "Testing", JsonDocument.Parse("{ \"Test\": true }").RootElement },
      { "Testicles", JsonDocument.Parse("{ \"Test\": true }").RootElement },
    };
    await tokenStore.SetPropertiesAsync(
      token,
      properties.ToImmutableDictionary(x => x.Key, x => x.Value),
      CancellationToken.None);

    // Assert
    Assert.NotNull(token.Properties);
  }

  [Fact]
  public async Task Should_ThrowException_When_ToUpdateTokenThatIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
      await tokenStore.UpdateAsync(default!, CancellationToken.None));
    Assert.Equal("token", exception.ParamName);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToUpdateTokenThatDoesntExist()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    await Assert.ThrowsAsync<OpenIddictExceptions.ConcurrencyException>(async () =>
      await tokenStore.UpdateAsync(new OpenIddictDynamoDbToken(), CancellationToken.None));
  }

  [Fact]
  public async Task Should_AllowOnlyOneUpdate_When_UpdatingTokenConcurrently()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var token = new OpenIddictDynamoDbToken();
    await tokenStore.CreateAsync(token, CancellationToken.None);
    var copies = new List<OpenIddictDynamoDbToken>();
    for (var index = 0; index < 5; index++)
    {
      copies.Add((await tokenStore.FindByIdAsync(token.Id, CancellationToken.None))!);
    }

    // Act
    var results = await Task.WhenAll(copies.Select(async x =>
    {
      try
      {
        await tokenStore.UpdateAsync(x, CancellationToken.None);
        return true;
      }
      catch (OpenIddictExceptions.ConcurrencyException)
      {
        return false;
      }
    }));

    // Assert
    Assert.Single(results, x => x);
  }

  [Fact]
  public async Task Should_KeepConcurrencyToken_When_TokenUpdateFails()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var token = new OpenIddictDynamoDbToken();
    await tokenStore.CreateAsync(token, CancellationToken.None);
    var staleConcurrencyToken = Guid.NewGuid().ToString();
    token.ConcurrencyToken = staleConcurrencyToken;

    // Act
    await Assert.ThrowsAsync<OpenIddictExceptions.ConcurrencyException>(async () =>
      await tokenStore.UpdateAsync(token, CancellationToken.None));

    // Assert
    Assert.Equal(staleConcurrencyToken, token.ConcurrencyToken);
  }

  [Fact]
  public async Task Should_RedeemTokenOnce_When_RedeemedConcurrently()
  {
    // Arrange
    var services = new ServiceCollection();
    services.AddLogging();
    services.AddOpenIddict().AddCore().UseDynamoDb().UseDatabase(_client).SetDefaultTableName(DatabaseFixture.TableName);
    var serviceProvider = services.BuildServiceProvider();
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(serviceProvider);
    var tokenStore = serviceProvider.GetRequiredService<OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>>();
    var tokenManager = serviceProvider.GetRequiredService<IOpenIddictTokenManager>();
    var token = new OpenIddictDynamoDbToken
    {
      Status = Statuses.Valid,
      Type = TokenTypeHints.RefreshToken,
      ExpirationDate = DateTime.UtcNow.AddDays(1),
    };
    await tokenStore.CreateAsync(token, CancellationToken.None);
    var copies = new List<OpenIddictDynamoDbToken>();
    for (var index = 0; index < 5; index++)
    {
      copies.Add((await tokenStore.FindByIdAsync(token.Id, CancellationToken.None))!);
    }

    // Act
    var results = await Task.WhenAll(copies.Select(x => tokenManager.TryRedeemAsync(x).AsTask()));

    // Assert
    Assert.Single(results, x => x);
    var redeemed = await tokenStore.FindByIdAsync(token.Id, CancellationToken.None);
    Assert.Equal(Statuses.Redeemed, redeemed!.Status);
  }

  [Fact]
  public async Task Should_CountEveryToken_When_CreatedConcurrently()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var beforeCount = await tokenStore.CountAsync(CancellationToken.None);

    // Act
    await Task.WhenAll(Enumerable.Range(0, 10)
      .Select(_ => tokenStore.CreateAsync(new OpenIddictDynamoDbToken(), CancellationToken.None).AsTask()));

    // Assert
    Assert.Equal(beforeCount + 10, await tokenStore.CountAsync(CancellationToken.None));
  }

  [Fact]
  public async Task Should_ThrowException_When_ConcurrencyTokenHasChanged()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var token = new OpenIddictDynamoDbToken();
    await tokenStore.CreateAsync(token, CancellationToken.None);

    // Act & Assert
    token.ConcurrencyToken = Guid.NewGuid().ToString();
    await Assert.ThrowsAsync<OpenIddictExceptions.ConcurrencyException>(async () =>
      await tokenStore.UpdateAsync(token, CancellationToken.None));
  }

  [Fact]
  public async Task Should_UpdateToken_When_TokenIsValid()
  {
    // Arrange
    var context = new DynamoDBContextBuilder()
      .WithDynamoDBClient(() => _client)
      .Build();
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var token = new OpenIddictDynamoDbToken();
    await tokenStore.CreateAsync(token, CancellationToken.None);

    // Act
    token.Subject = "testing-to-update";
    await tokenStore.UpdateAsync(token, CancellationToken.None);

    // Assert
    var databaseToken = await context.LoadAsync<OpenIddictDynamoDbToken>(token.PartitionKey, token.SortKey);
    Assert.NotNull(databaseToken);
    Assert.Equal(databaseToken.Subject, token.Subject);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToSetApplicationIdAndTokenIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
      await tokenStore.SetApplicationIdAsync(default!, default, CancellationToken.None));
    Assert.Equal("token", exception.ParamName);
  }

  [Fact]
  public async Task Should_SetApplicationId_When_TokenIsValid()
  {
    // Arrange
    var context = new DynamoDBContextBuilder()
      .WithDynamoDBClient(() => _client)
      .Build();
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var token = new OpenIddictDynamoDbToken();

    // Act
    var value = Guid.NewGuid().ToString();
    await tokenStore.SetApplicationIdAsync(token, value, CancellationToken.None);

    // Assert
    Assert.Equal(value, token.ApplicationId);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToSetAuthorizationIdAndTokenIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
        await tokenStore.SetAuthorizationIdAsync(default!, default, CancellationToken.None));
    Assert.Equal("token", exception.ParamName);
  }

  [Fact]
  public async Task Should_SetAuthorizationId_When_TokenIsValid()
  {
    // Arrange
    var context = new DynamoDBContextBuilder()
      .WithDynamoDBClient(() => _client)
      .Build();
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var token = new OpenIddictDynamoDbToken();

    // Act
    var value = Guid.NewGuid().ToString();
    await tokenStore.SetAuthorizationIdAsync(token, value, CancellationToken.None);

    // Assert
    Assert.Equal(value, token.AuthorizationId);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToSetCreationDateAndTokenIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
      await tokenStore.SetCreationDateAsync(default!, default, CancellationToken.None));
    Assert.Equal("token", exception.ParamName);
  }

  [Fact]
  public async Task Should_SetCreationDate_When_TokenIsValid()
  {
    // Arrange
    var context = new DynamoDBContextBuilder()
      .WithDynamoDBClient(() => _client)
      .Build();
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var token = new OpenIddictDynamoDbToken();

    // Act
    var value = DateTimeOffset.UtcNow;
    await tokenStore.SetCreationDateAsync(token, value, CancellationToken.None);

    // Assert
    Assert.Equal(value.UtcDateTime, token.CreationDate);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToSetExpirationDateAndTokenIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
      await tokenStore.SetExpirationDateAsync(default!, default, CancellationToken.None));
    Assert.Equal("token", exception.ParamName);
  }

  [Fact]
  public async Task Should_SetExpirationDate_When_TokenIsValid()
  {
    // Arrange
    var context = new DynamoDBContextBuilder()
      .WithDynamoDBClient(() => _client)
      .Build();
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var token = new OpenIddictDynamoDbToken();

    // Act
    var value = DateTimeOffset.UtcNow;
    await tokenStore.SetExpirationDateAsync(token, value, CancellationToken.None);

    // Assert
    Assert.Equal(value.UtcDateTime, token.ExpirationDate);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToSetRedemptionDateAndTokenIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
        await tokenStore.SetRedemptionDateAsync(default!, default, CancellationToken.None));
    Assert.Equal("token", exception.ParamName);
  }

  [Fact]
  public async Task Should_SetRedemptionDate_When_TokenIsValid()
  {
    // Arrange
    var context = new DynamoDBContextBuilder()
      .WithDynamoDBClient(() => _client)
      .Build();
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var token = new OpenIddictDynamoDbToken();

    // Act
    var value = DateTimeOffset.UtcNow;
    await tokenStore.SetRedemptionDateAsync(token, value, CancellationToken.None);

    // Assert
    Assert.Equal(value.UtcDateTime, token.RedemptionDate);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToSetPayloadAndTokenIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
        await tokenStore.SetPayloadAsync(default!, default, CancellationToken.None));
    Assert.Equal("token", exception.ParamName);
  }

  [Fact]
  public async Task Should_SetPayload_When_TokenIsValid()
  {
    // Arrange
    var context = new DynamoDBContextBuilder()
      .WithDynamoDBClient(() => _client)
      .Build();
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var token = new OpenIddictDynamoDbToken();

    // Act
    var value = Guid.NewGuid().ToString();
    await tokenStore.SetPayloadAsync(token, value, CancellationToken.None);

    // Assert
    Assert.Equal(value, token.Payload);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToSetStatusAndTokenIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
        await tokenStore.SetStatusAsync(default!, default, CancellationToken.None));
    Assert.Equal("token", exception.ParamName);
  }

  [Fact]
  public async Task Should_SetStatus_When_TokenIsValid()
  {
    // Arrange
    var context = new DynamoDBContextBuilder()
      .WithDynamoDBClient(() => _client)
      .Build();
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var token = new OpenIddictDynamoDbToken();

    // Act
    var value = Guid.NewGuid().ToString();
    await tokenStore.SetStatusAsync(token, value, CancellationToken.None);

    // Assert
    Assert.Equal(value, token.Status);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToSetSubjectAndTokenIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
      await tokenStore.SetSubjectAsync(default!, default, CancellationToken.None));
    Assert.Equal("token", exception.ParamName);
  }

  [Fact]
  public async Task Should_SetSubject_When_TokenIsValid()
  {
    // Arrange
    var context = new DynamoDBContextBuilder()
      .WithDynamoDBClient(() => _client)
      .Build();
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var token = new OpenIddictDynamoDbToken();

    // Act
    var value = Guid.NewGuid().ToString();
    await tokenStore.SetSubjectAsync(token, value, CancellationToken.None);

    // Assert
    Assert.Equal(value, token.Subject);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToSetTypeAndTokenIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
        await tokenStore.SetTypeAsync(default!, default, CancellationToken.None));
    Assert.Equal("token", exception.ParamName);
  }

  [Fact]
  public async Task Should_SetType_When_TokenIsValid()
  {
    // Arrange
    var context = new DynamoDBContextBuilder()
      .WithDynamoDBClient(() => _client)
      .Build();
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var token = new OpenIddictDynamoDbToken();

    // Act
    var value = Guid.NewGuid().ToString();
    await tokenStore.SetTypeAsync(token, value, CancellationToken.None);

    // Assert
    Assert.Equal(value, token.Type);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToSetReferenceIdAndTokenIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
      await tokenStore.SetReferenceIdAsync(default!, default, CancellationToken.None));
    Assert.Equal("token", exception.ParamName);
  }

  [Fact]
  public async Task Should_SetReferenceId_When_TokenIsValid()
  {
    // Arrange
    var context = new DynamoDBContextBuilder()
      .WithDynamoDBClient(() => _client)
      .Build();
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var token = new OpenIddictDynamoDbToken();

    // Act
    var value = Guid.NewGuid().ToString();
    await tokenStore.SetReferenceIdAsync(token, value, CancellationToken.None);

    // Assert
    Assert.Equal(value, token.ReferenceId);
  }

  [Fact]
  public async Task Should_OnlyReturnTokens_When_SubjectAndApplicationAlsoHaveAuthorizations()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = await CreateTokenStore();
    var application = new OpenIddictDynamoDbApplication { RedirectUris = ["https://example.com/callback"] };
    await new OpenIddictDynamoDbApplicationStore<OpenIddictDynamoDbApplication>(options).CreateAsync(application, CancellationToken.None);
    var subject = $"subject-{Guid.NewGuid()}";
    await new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options).CreateAsync(new()
    {
      Subject = subject,
      ApplicationId = application.Id,
      Status = Statuses.Valid,
      Type = AuthorizationTypes.AdHoc,
    }, CancellationToken.None);
    await CreateToken(tokenStore, subject, application.Id, Statuses.Valid, TokenTypeHints.AccessToken);

    // Act
    var bySubject = await TestUtils.ToListAsync(tokenStore.FindBySubjectAsync(subject, CancellationToken.None));
    var byApplication = await TestUtils.ToListAsync(tokenStore.FindByApplicationIdAsync(application.Id, CancellationToken.None));
    var byFilters = await TestUtils.ToListAsync(tokenStore.FindAsync(subject, application.Id, null, null, CancellationToken.None));
    var tokenCount = await TestUtils.CountItemsAsync(_client, "TOKEN#", "#TOKEN#");
    var revoked = await tokenStore.RevokeBySubjectAsync(subject, CancellationToken.None);

    // Assert
    Assert.Single(bySubject);
    Assert.Single(byApplication);
    Assert.Single(byFilters);
    Assert.Equal(1, revoked);
    Assert.Equal(tokenCount, await TestUtils.CountItemsAsync(_client, "TOKEN#", "#TOKEN#"));
  }

  [Fact]
  public async Task Should_FilterByStatus_When_FindingTokensWithoutClient()
  {
    // Arrange
    var tokenStore = await CreateTokenStore();
    var subject = $"subject-{Guid.NewGuid()}";
    await CreateToken(tokenStore, subject, "application-a", Statuses.Valid, TokenTypeHints.AccessToken);
    await CreateToken(tokenStore, subject, "application-b", Statuses.Valid, TokenTypeHints.AccessToken);
    await CreateToken(tokenStore, subject, "application-a", Statuses.Revoked, TokenTypeHints.AccessToken);

    // Act
    var tokens = await TestUtils.ToListAsync(tokenStore.FindAsync(subject, null, Statuses.Valid, null, CancellationToken.None));

    // Assert
    Assert.Equal(2, tokens.Count);
    Assert.All(tokens, x => Assert.Equal(Statuses.Valid, x.Status));
  }

  [Fact]
  public async Task Should_FilterByType_When_FindingTokensWithoutStatus()
  {
    // Arrange
    var tokenStore = await CreateTokenStore();
    var subject = $"subject-{Guid.NewGuid()}";
    await CreateToken(tokenStore, subject, "application-a", Statuses.Valid, TokenTypeHints.AccessToken);
    await CreateToken(tokenStore, subject, "application-a", Statuses.Revoked, TokenTypeHints.AccessToken);
    await CreateToken(tokenStore, subject, "application-a", Statuses.Valid, TokenTypeHints.RefreshToken);

    // Act
    var tokens = await TestUtils.ToListAsync(tokenStore.FindAsync(
      subject, "application-a", null, TokenTypeHints.AccessToken, CancellationToken.None));

    // Assert
    Assert.Equal(2, tokens.Count);
    Assert.All(tokens, x => Assert.Equal(TokenTypeHints.AccessToken, x.Type));
  }

  [Fact]
  public async Task Should_FilterByClient_When_FindingTokensWithoutSubject()
  {
    // Arrange
    var tokenStore = await CreateTokenStore();
    var client = $"application-{Guid.NewGuid()}";
    await CreateToken(tokenStore, "subject-a", client, Statuses.Valid, TokenTypeHints.AccessToken);
    await CreateToken(tokenStore, "subject-b", client, Statuses.Revoked, TokenTypeHints.AccessToken);
    await CreateToken(tokenStore, "subject-a", $"application-{Guid.NewGuid()}", Statuses.Valid, TokenTypeHints.AccessToken);

    // Act
    var tokens = await TestUtils.ToListAsync(tokenStore.FindAsync(null, client, null, null, CancellationToken.None));
    var validTokens = await TestUtils.ToListAsync(tokenStore.FindAsync(null, client, Statuses.Valid, null, CancellationToken.None));

    // Assert
    Assert.Equal(2, tokens.Count);
    Assert.All(tokens, x => Assert.Equal(client, x.ApplicationId));
    Assert.Equal("subject-a", Assert.Single(validTokens).Subject);
  }

  [Fact]
  public async Task Should_MatchClientExactly_When_FindingTokens()
  {
    // Arrange
    var tokenStore = await CreateTokenStore();
    var subject = $"subject-{Guid.NewGuid()}";
    await CreateToken(tokenStore, subject, "application-1", Statuses.Valid, TokenTypeHints.AccessToken);
    await CreateToken(tokenStore, subject, "application-10", Statuses.Valid, TokenTypeHints.AccessToken);

    // Act
    var tokens = await TestUtils.ToListAsync(tokenStore.FindAsync(subject, "application-1", null, null, CancellationToken.None));

    // Assert
    Assert.Equal("application-1", Assert.Single(tokens).ApplicationId);
  }

  [Fact]
  public async Task Should_KeepAuthorization_When_RedeemingTokenWhileOtherTokensAreValid()
  {
    // Arrange
    var tokenStore = await CreateTokenStore();
    var authorization = await CreateAuthorization(AuthorizationTypes.AdHoc);
    var code = await CreateToken(tokenStore, authorization.Id, DateTime.UtcNow.AddMinutes(5));
    var refreshToken = await CreateToken(tokenStore, authorization.Id, DateTime.UtcNow.AddDays(14));

    // Act
    code.Status = Statuses.Redeemed;
    await tokenStore.UpdateAsync(code, CancellationToken.None);

    // Assert
    var timeToLive = await GetTimeToLive(authorization);
    Assert.NotNull(timeToLive);
    Assert.True(timeToLive >= refreshToken.ExpirationDate!.Value.AddSeconds(-1));
  }

  [Fact]
  public async Task Should_ExtendAdHocAuthorization_When_TokenExpiresLater()
  {
    // Arrange
    var tokenStore = await CreateTokenStore();
    var authorization = await CreateAuthorization(AuthorizationTypes.AdHoc);
    var shortLived = await CreateToken(tokenStore, authorization.Id, DateTime.UtcNow.AddHours(1));
    var afterFirstToken = await GetTimeToLive(authorization);

    // Act
    var longLived = await CreateToken(tokenStore, authorization.Id, DateTime.UtcNow.AddDays(14));
    var afterSecondToken = await GetTimeToLive(authorization);
    longLived.Status = Statuses.Revoked;
    await tokenStore.UpdateAsync(longLived, CancellationToken.None);
    var afterRevocation = await GetTimeToLive(authorization);

    // Assert
    Assert.True(Math.Abs((afterFirstToken!.Value - shortLived.ExpirationDate!.Value).TotalSeconds) <= 1);
    Assert.True(Math.Abs((afterSecondToken!.Value - longLived.ExpirationDate!.Value).TotalSeconds) <= 1);
    Assert.Equal(afterSecondToken, afterRevocation);
  }

  [Fact]
  public async Task Should_NotExpirePermanentAuthorization_When_TokensChange()
  {
    // Arrange
    var tokenStore = await CreateTokenStore();
    var authorization = await CreateAuthorization(AuthorizationTypes.Permanent);
    var token = await CreateToken(tokenStore, authorization.Id, DateTime.UtcNow.AddHours(1));

    // Act
    token.Status = Statuses.Redeemed;
    await tokenStore.UpdateAsync(token, CancellationToken.None);

    // Assert
    Assert.Null(await GetTimeToLive(authorization));
  }

  [Fact]
  public async Task Should_NotExtendRevokedAuthorization_When_TokenIsCreated()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = await CreateTokenStore();
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    var authorization = await CreateAuthorization(AuthorizationTypes.AdHoc);
    authorization.Status = Statuses.Revoked;
    await authorizationStore.UpdateAsync(authorization, CancellationToken.None);
    var afterRevocation = await GetTimeToLive(authorization);

    // Act
    await CreateToken(tokenStore, authorization.Id, DateTime.UtcNow.AddDays(14));

    // Assert
    Assert.NotNull(afterRevocation);
    Assert.Equal(afterRevocation, await GetTimeToLive(authorization));
  }

  private async Task<OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>> CreateTokenStore()
  {
    var options = TestUtils.GetOptions(new() { Database = _client });
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    return new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
  }

  private static async Task CreateToken(
    OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken> tokenStore,
    string subject,
    string applicationId,
    string status,
    string type) => await tokenStore.CreateAsync(new OpenIddictDynamoDbToken
    {
      Subject = subject,
      ApplicationId = applicationId,
      Status = status,
      Type = type,
    }, CancellationToken.None);

  private static async Task<OpenIddictDynamoDbToken> CreateToken(
    OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken> tokenStore,
    string authorizationId,
    DateTime expirationDate)
  {
    var token = new OpenIddictDynamoDbToken
    {
      AuthorizationId = authorizationId,
      Status = Statuses.Valid,
      ExpirationDate = expirationDate,
    };
    await tokenStore.CreateAsync(token, CancellationToken.None);
    return token;
  }

  private async Task<OpenIddictDynamoDbAuthorization> CreateAuthorization(string type)
  {
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorization = new OpenIddictDynamoDbAuthorization
    {
      Status = Statuses.Valid,
      Type = type,
    };
    await new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options)
      .CreateAsync(authorization, CancellationToken.None);
    return authorization;
  }

  private async Task<DateTime?> GetTimeToLive(OpenIddictDynamoDbAuthorization authorization)
  {
    var response = await _client.GetItemAsync(new()
    {
      TableName = DatabaseFixture.TableName,
      Key = new()
      {
        { "PartitionKey", new(authorization.PartitionKey) },
        { "SortKey", new(authorization.SortKey) },
      },
      ConsistentRead = true,
    });
    return response.Item.TryGetValue("ttl", out var timeToLive)
      ? DateTimeOffset.FromUnixTimeSeconds(long.Parse(timeToLive.N)).UtcDateTime
      : null;
  }

  [Fact]
  public async Task Should_ReturnEmptyList_When_FindingTokensWithNoMatch()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act
    var tokens = tokenStore.FindAsync("test", "test", null, null, CancellationToken.None);

    // Assert
    var matchedTokens = new List<OpenIddictDynamoDbToken>();
    await foreach (var token in tokens)
    {
      matchedTokens.Add(token);
    }
    Assert.Empty(matchedTokens);
  }

  [Fact]
  public async Task Should_ReturnListOffOne_When_FindingTokensWithMatch()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    var uniqueKey = Guid.NewGuid().ToString();
    foreach (var index in Enumerable.Range(0, 10))
    {
      await tokenStore.CreateAsync(new OpenIddictDynamoDbToken
      {
        Subject = $"{index}-{uniqueKey}",
        ApplicationId = $"{index}-{uniqueKey}",
      }, CancellationToken.None);
    }

    // Act
    var tokens = tokenStore.FindAsync($"5-{uniqueKey}", $"5-{uniqueKey}", null, null, CancellationToken.None);

    // Assert
    var matchedTokens = new List<OpenIddictDynamoDbToken>();
    await foreach (var token in tokens)
    {
      matchedTokens.Add(token);
    }
    Assert.Single(matchedTokens);
  }

  [Fact]
  public async Task Should_ReturnListAll_When_FindingTokensWithoutParameters()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    var suffix = Guid.NewGuid().ToString();
    var count = 10;

    foreach (var index in Enumerable.Range(0, count))
    {
      await tokenStore.CreateAsync(new OpenIddictDynamoDbToken
      {
        Subject = $"{index}-{suffix}",
        ApplicationId = index.ToString(),
      }, CancellationToken.None);
    }

    // Act
    var tokens = tokenStore.FindAsync(null, null, null, null, CancellationToken.None);

    // Assert
    var matchedTokens = new List<OpenIddictDynamoDbToken>();
    await foreach (var token in tokens)
    {
      if (token.Subject?.EndsWith(suffix) == true)
      {
        matchedTokens.Add(token);
      }
    }
    Assert.Equal(count, matchedTokens.Count);
  }

  [Fact]
  public async Task Should_ReturnListOffMany_When_FindingTokensWithMatch()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    var subject = Guid.NewGuid().ToString();
    var applicationId = Guid.NewGuid().ToString();
    var applicationCount = 5;

    foreach (var index in Enumerable.Range(0, 10))
    {
      await tokenStore.CreateAsync(new OpenIddictDynamoDbToken
      {
        Subject = index < applicationCount ? subject : index.ToString(),
        ApplicationId = index < applicationCount ? applicationId : index.ToString(),
      }, CancellationToken.None);
    }

    // Act
    var tokens = tokenStore.FindAsync(subject, applicationId, null, null, CancellationToken.None);

    // Assert
    var matchedTokens = new List<OpenIddictDynamoDbToken>();
    await foreach (var token in tokens)
    {
      matchedTokens.Add(token);
    }
    Assert.Equal(applicationCount, matchedTokens.Count);
  }

  [Fact]
  public async Task Should_ReturnEmptyList_When_FindingTokensWithStatusAndNoMatch()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act
    var tokens = tokenStore.FindAsync("test", "test", "test", null, CancellationToken.None);

    // Assert
    var matchedTokens = new List<OpenIddictDynamoDbToken>();
    await foreach (var token in tokens)
    {
      matchedTokens.Add(token);
    }
    Assert.Empty(matchedTokens);
  }

  [Fact]
  public async Task Should_ReturnListOffOne_When_FindingTokensWithStatusAndMatch()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    var status = Guid.NewGuid().ToString();

    foreach (var index in Enumerable.Range(0, 10))
    {
      await tokenStore.CreateAsync(new OpenIddictDynamoDbToken
      {
        Subject = index.ToString(),
        ApplicationId = index.ToString(),
        Status = status,
      }, CancellationToken.None);
    }

    // Act
    var tokens = tokenStore.FindAsync("5", "5", status, null, CancellationToken.None);

    // Assert
    var matchedTokens = new List<OpenIddictDynamoDbToken>();
    await foreach (var token in tokens)
    {
      matchedTokens.Add(token);
    }
    Assert.Single(matchedTokens);
  }

  [Fact]
  public async Task Should_ReturnListOffMany_When_FindingTokensWithStatusAndMatch()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    var subject = Guid.NewGuid().ToString();
    var applicationId = Guid.NewGuid().ToString();
    var status = Guid.NewGuid().ToString();
    var applicationCount = 5;

    foreach (var index in Enumerable.Range(0, 10))
    {
      await tokenStore.CreateAsync(new OpenIddictDynamoDbToken
      {
        Subject = index < applicationCount ? subject : index.ToString(),
        ApplicationId = index < applicationCount ? applicationId : index.ToString(),
        Status = status,
      }, CancellationToken.None);
    }

    // Act
    var tokens = tokenStore.FindAsync(subject, applicationId, status, null, CancellationToken.None);

    // Assert
    var matchedTokens = new List<OpenIddictDynamoDbToken>();
    await foreach (var token in tokens)
    {
      matchedTokens.Add(token);
    }
    Assert.Equal(applicationCount, matchedTokens.Count);
  }

  [Fact]
  public async Task Should_ReturnEmptyList_When_FindingTokensWithStatusAndTypeAndNoMatch()
  {
    // Arrange
    var context = new DynamoDBContextBuilder()
      .WithDynamoDBClient(() => _client)
      .Build();
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act
    var tokens = tokenStore.FindAsync("test", "test", "test", "test", CancellationToken.None);

    // Assert
    var matchedTokens = new List<OpenIddictDynamoDbToken>();
    await foreach (var token in tokens)
    {
      matchedTokens.Add(token);
    }
    Assert.Empty(matchedTokens);
  }

  [Fact]
  public async Task Should_ReturnListOffOne_When_FindingTokensWithStatusAndTypeAndMatch()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    var status = Guid.NewGuid().ToString();
    var type = Guid.NewGuid().ToString();

    foreach (var index in Enumerable.Range(0, 10))
    {
      await tokenStore.CreateAsync(new OpenIddictDynamoDbToken
      {
        Subject = index.ToString(),
        ApplicationId = index.ToString(),
        Status = status,
        Type = type,
      }, CancellationToken.None);
    }

    // Act
    var tokens = tokenStore.FindAsync("5", "5", status, type, CancellationToken.None);

    // Assert
    var matchedTokens = new List<OpenIddictDynamoDbToken>();
    await foreach (var token in tokens)
    {
      matchedTokens.Add(token);
    }
    Assert.Single(matchedTokens);
  }

  [Fact]
  public async Task Should_ReturnListOffMany_When_FindingTokensWithStatusAndTypeAndMatch()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    var subject = Guid.NewGuid().ToString();
    var applicationId = Guid.NewGuid().ToString();
    var status = Guid.NewGuid().ToString();
    var type = Guid.NewGuid().ToString();
    var applicationCount = 5;

    foreach (var index in Enumerable.Range(0, 10))
    {
      await tokenStore.CreateAsync(new OpenIddictDynamoDbToken
      {
        Subject = index < applicationCount ? subject : index.ToString(),
        ApplicationId = index < applicationCount ? applicationId : index.ToString(),
        Status = status,
        Type = type,
      }, CancellationToken.None);
    }

    // Act
    var tokens = tokenStore.FindAsync(subject, applicationId, status, null, CancellationToken.None);

    // Assert
    var matchedTokens = new List<OpenIddictDynamoDbToken>();
    await foreach (var token in tokens)
    {
      matchedTokens.Add(token);
    }
    Assert.Equal(applicationCount, matchedTokens.Count);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToFindTokenByIdAndIdentifierIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
        await tokenStore.FindByIdAsync(default!, CancellationToken.None));
    Assert.Equal("identifier", exception.ParamName);
  }

  [Fact]
  public async Task Should_ReturnToken_When_FindingTokensByIdWithMatch()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    var id = Guid.NewGuid().ToString();
    await tokenStore.CreateAsync(new OpenIddictDynamoDbToken
    {
      Id = id,
    }, CancellationToken.None);

    // Act
    var token = await tokenStore.FindByIdAsync(id, CancellationToken.None);

    // Assert
    Assert.NotNull(token);
    Assert.Equal(id, token!.Id);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToFindTokenByApplicationIdAndIdentifierIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = Assert.Throws<ArgumentNullException>(() =>
        tokenStore.FindByApplicationIdAsync(default!, CancellationToken.None));
    Assert.Equal("identifier", exception.ParamName);
  }

  [Fact]
  public async Task Should_ReturnToken_When_FindingTokensByApplicationIdWithMatch()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    var id = Guid.NewGuid().ToString();
    await tokenStore.CreateAsync(new OpenIddictDynamoDbToken
    {
      ApplicationId = id,
    }, CancellationToken.None);

    // Act
    var tokens = tokenStore.FindByApplicationIdAsync(id, CancellationToken.None);

    // Assert
    var matchedTokens = new List<OpenIddictDynamoDbToken>();
    await foreach (var token in tokens)
    {
      matchedTokens.Add(token);
    }
    Assert.Single(matchedTokens);
    Assert.Equal(id, matchedTokens[0].ApplicationId);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToFindTokenBySubjectAndIdentifierIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = Assert.Throws<ArgumentNullException>(() =>
        tokenStore.FindBySubjectAsync(default!, CancellationToken.None));
    Assert.Equal("subject", exception.ParamName);
  }

  [Fact]
  public async Task Should_ReturnToken_When_FindingTokensBySubjectWithMatch()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    var subject = "some-subject";
    await tokenStore.CreateAsync(new OpenIddictDynamoDbToken
    {
      Subject = subject,
    }, CancellationToken.None);

    // Act
    var tokens = tokenStore.FindBySubjectAsync(subject, CancellationToken.None);

    // Assert
    var matchedTokens = new List<OpenIddictDynamoDbToken>();
    await foreach (var token in tokens)
    {
      matchedTokens.Add(token);
    }
    Assert.Single(matchedTokens);
    Assert.Equal(subject, matchedTokens[0].Subject);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToFindTokenByAuthorizationIdAndIdentifierIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = Assert.Throws<ArgumentNullException>(() =>
        tokenStore.FindByAuthorizationIdAsync(default!, CancellationToken.None));
    Assert.Equal("identifier", exception.ParamName);
  }

  [Fact]
  public async Task Should_ReturnToken_When_FindingTokensByAuthorizationIdWithMatch()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    var authorizationId = Guid.NewGuid().ToString();
    await tokenStore.CreateAsync(new OpenIddictDynamoDbToken
    {
      AuthorizationId = authorizationId,
    }, CancellationToken.None);

    // Act
    var tokens = tokenStore.FindByAuthorizationIdAsync(authorizationId, CancellationToken.None);

    // Assert
    var matchedTokens = new List<OpenIddictDynamoDbToken>();
    await foreach (var token in tokens)
    {
      matchedTokens.Add(token);
    }
    Assert.Single(matchedTokens);
    Assert.Equal(authorizationId, matchedTokens[0].AuthorizationId);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToFindTokenByReferenceIdAndIdentifierIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
        await tokenStore.FindByReferenceIdAsync(default!, CancellationToken.None));
    Assert.Equal("identifier", exception.ParamName);
  }

  [Fact]
  public async Task Should_ReturnToken_When_FindingTokensByReferenceIdWithMatch()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    var referenceId = Guid.NewGuid().ToString();
    await tokenStore.CreateAsync(new OpenIddictDynamoDbToken
    {
      ReferenceId = referenceId,
    }, CancellationToken.None);

    // Act
    var token = await tokenStore.FindByReferenceIdAsync(referenceId, CancellationToken.None);

    // Assert
    Assert.NotNull(token);
    Assert.Equal(referenceId, token!.ReferenceId);
  }

  [Fact]
  public async Task Should_DeleteAllTokens_When_AllTokensHasExpired()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    foreach (var _ in Enumerable.Range(0, 10))
    {
      await tokenStore.CreateAsync(new OpenIddictDynamoDbToken
      {
        CreationDate = DateTime.UtcNow.AddDays(-5),
      }, CancellationToken.None);
    }

    // Act
    var beforeCount = await tokenStore.CountAsync(CancellationToken.None);
    await tokenStore.PruneAsync(DateTime.UtcNow.AddDays(-4), CancellationToken.None);

    // Assert
    var count = await tokenStore.CountAsync(CancellationToken.None);
    Assert.Equal(beforeCount - 10, count);
  }

  [Fact]
  public async Task Should_NotDeleteAnyTokens_When_TheyAreOldButNotExpired()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    var numberOfTokens = 10;
    foreach (var _ in Enumerable.Range(0, numberOfTokens))
    {
      var authorization = new OpenIddictDynamoDbAuthorization
      {
        Status = Statuses.Valid,
      };
      await authorizationStore.CreateAsync(authorization, CancellationToken.None);
      await tokenStore.CreateAsync(new OpenIddictDynamoDbToken
      {
        CreationDate = DateTime.UtcNow.AddDays(-5),
        ExpirationDate = DateTime.UtcNow.AddHours(1),
        AuthorizationId = authorization.Id,
        Status = Statuses.Valid,
      }, CancellationToken.None);
    }

    // Act
    var beforeCount = await tokenStore.CountAsync(CancellationToken.None);
    await tokenStore.PruneAsync(DateTime.UtcNow.AddDays(-4), CancellationToken.None);

    // Assert
    var count = await tokenStore.CountAsync(CancellationToken.None);
    Assert.Equal(beforeCount, count);
  }

  [Fact]
  public async Task Should_DeleteAllTokens_When_TheyHaveNoValidAuthorizations()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    foreach (var index in Enumerable.Range(0, 10))
    {
      var authorization = new OpenIddictDynamoDbAuthorization
      {
        Status = Statuses.Inactive,
      };
      await authorizationStore.CreateAsync(authorization, CancellationToken.None);
      await tokenStore.CreateAsync(new OpenIddictDynamoDbToken
      {
        CreationDate = DateTime.UtcNow.AddDays(-5),
        ExpirationDate = DateTime.UtcNow.AddHours(1),
        AuthorizationId = authorization.Id,
        Status = Statuses.Valid,
      }, CancellationToken.None);
    }

    // Act
    var beforeCount = await tokenStore.CountAsync(CancellationToken.None);
    await tokenStore.PruneAsync(DateTime.UtcNow.AddDays(-4), CancellationToken.None);

    // Assert
    var count = await tokenStore.CountAsync(CancellationToken.None);
    Assert.Equal(beforeCount - 10, count);
  }

  [Fact]
  public async Task Should_DeleteSomeTokens_When_SomeAreOutsideOfTheThresholdRange()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    foreach (var index in Enumerable.Range(0, 10))
    {
      var authorization = new OpenIddictDynamoDbAuthorization
      {
        Status = Statuses.Inactive,
      };
      await authorizationStore.CreateAsync(authorization, CancellationToken.None);
      await tokenStore.CreateAsync(new OpenIddictDynamoDbToken
      {
        CreationDate = DateTime.UtcNow.AddDays(-index),
        ExpirationDate = DateTime.UtcNow.AddHours(1),
        AuthorizationId = authorization.Id,
        Status = Statuses.Valid,
      }, CancellationToken.None);
    }

    // Act
    var beforeCount = await tokenStore.CountAsync(CancellationToken.None);
    await tokenStore.PruneAsync(DateTime.UtcNow.AddDays(-5), CancellationToken.None);

    // Assert
    var count = await tokenStore.CountAsync(CancellationToken.None);
    Assert.Equal(beforeCount - 5, count);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToRevokeByAuthorizationIdAndIdentifierIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
        await tokenStore.RevokeByAuthorizationIdAsync(default!, CancellationToken.None));
    Assert.Equal("identifier", exception.ParamName);
  }

  [Fact]
  public async Task Should_RevokeTokens_When_TryingToRevokeByAuthorizationId()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    var authorizationId = Guid.NewGuid().ToString();
    foreach (var _ in Enumerable.Range(0, 10))
    {
      var authorization = new OpenIddictDynamoDbAuthorization
      {
        Id = authorizationId,
        Status = Statuses.Valid,
      };
      await authorizationStore.CreateAsync(authorization, CancellationToken.None);
      await tokenStore.CreateAsync(new OpenIddictDynamoDbToken
      {
        AuthorizationId = authorizationId,
        Status = Statuses.Valid,
      }, CancellationToken.None);
    }

    // Act
    var matchedTokensCount = await tokenStore.RevokeByAuthorizationIdAsync(authorizationId, CancellationToken.None);

    // Assert
    Assert.Equal(10, matchedTokensCount);
    var tokens = tokenStore.FindByAuthorizationIdAsync(authorizationId, CancellationToken.None);
    await foreach (var token in tokens)
    {
      Assert.Equal(Statuses.Revoked, token.Status);
      Assert.NotNull(token.TTL);
    }
  }

  [Theory]
  [InlineData("authorization")]
  [InlineData("application")]
  [InlineData("subject")]
  [InlineData("filters")]
  public async Task Should_KeepTokenUntilItExpires_When_Revoking(string revokeBy)
  {
    // Arrange
    var tokenStore = await CreateTokenStore();
    var token = new OpenIddictDynamoDbToken
    {
      ApplicationId = Guid.NewGuid().ToString(),
      AuthorizationId = Guid.NewGuid().ToString(),
      Subject = Guid.NewGuid().ToString(),
      Status = Statuses.Valid,
      ExpirationDate = DateTime.UtcNow.AddDays(14),
    };
    await tokenStore.CreateAsync(token, CancellationToken.None);

    // Act
    var revoked = revokeBy switch
    {
      "authorization" => await tokenStore.RevokeByAuthorizationIdAsync(token.AuthorizationId, CancellationToken.None),
      "application" => await tokenStore.RevokeByApplicationIdAsync(token.ApplicationId, CancellationToken.None),
      "subject" => await tokenStore.RevokeBySubjectAsync(token.Subject, CancellationToken.None),
      _ => await tokenStore.RevokeAsync(token.Subject, token.ApplicationId, null, null, CancellationToken.None),
    };

    // Assert
    Assert.Equal(1, revoked);
    var stored = await tokenStore.FindByIdAsync(token.Id, CancellationToken.None);
    Assert.Equal(Statuses.Revoked, stored!.Status);
    Assert.True(Math.Abs((stored.TTL!.Value.ToUniversalTime() - token.ExpirationDate!.Value).TotalSeconds) <= 1);
  }

  [Theory]
  [InlineData(Statuses.Redeemed)]
  [InlineData(Statuses.Revoked)]
  public async Task Should_KeepTokenUntilItExpires_When_UpdatingStatus(string status)
  {
    // Arrange
    var tokenStore = await CreateTokenStore();
    var token = await CreateToken(tokenStore, Guid.NewGuid().ToString(), DateTime.UtcNow.AddDays(14));

    // Act
    token.Status = status;
    await tokenStore.UpdateAsync(token, CancellationToken.None);

    // Assert
    var stored = await tokenStore.FindByIdAsync(token.Id, CancellationToken.None);
    Assert.Equal(status, stored!.Status);
    Assert.True(Math.Abs((stored.TTL!.Value.ToUniversalTime() - token.ExpirationDate!.Value).TotalSeconds) <= 1);
  }

  [Theory]
  [InlineData("authorization")]
  [InlineData("application")]
  [InlineData("subject")]
  [InlineData("filters")]
  public async Task Should_ThrowException_When_UpdatingTokenLoadedBeforeItWasRevoked(string revokeBy)
  {
    // Arrange
    var tokenStore = await CreateTokenStore();
    var token = new OpenIddictDynamoDbToken
    {
      Subject = Guid.NewGuid().ToString(),
      ApplicationId = Guid.NewGuid().ToString(),
      AuthorizationId = Guid.NewGuid().ToString(),
      Status = Statuses.Valid,
    };
    await tokenStore.CreateAsync(token, CancellationToken.None);
    var loaded = await tokenStore.FindByIdAsync(token.Id, CancellationToken.None);

    // Act
    var revoked = revokeBy switch
    {
      "authorization" => await tokenStore.RevokeByAuthorizationIdAsync(token.AuthorizationId, CancellationToken.None),
      "application" => await tokenStore.RevokeByApplicationIdAsync(token.ApplicationId, CancellationToken.None),
      "subject" => await tokenStore.RevokeBySubjectAsync(token.Subject, CancellationToken.None),
      _ => await tokenStore.RevokeAsync(token.Subject, token.ApplicationId, null, null, CancellationToken.None),
    };

    // Assert
    Assert.Equal(1, revoked);
    await Assert.ThrowsAsync<OpenIddictExceptions.ConcurrencyException>(async () =>
      await tokenStore.UpdateAsync(loaded!, CancellationToken.None));
    var stored = await tokenStore.FindByIdAsync(token.Id, CancellationToken.None);
    Assert.Equal(Statuses.Revoked, stored!.Status);
  }

  [Fact]
  public async Task Should_RevokeAllMatches_When_Revoking()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    var status = Statuses.Valid;
    var suffix = Guid.NewGuid().ToString();

    foreach (var index in Enumerable.Range(0, 10))
    {
      await tokenStore.CreateAsync(new OpenIddictDynamoDbToken
      {
        Subject = $"{index}{suffix}",
        ApplicationId = $"{index}{suffix}",
        Status = status,
      }, CancellationToken.None);
    }

    // Act
    var match = $"{5}{suffix}";
    var revokeCount = await tokenStore.RevokeAsync(
      match,
      match,
      status,
      null,
      CancellationToken.None);

    // Assert
    Assert.Equal(1, revokeCount);
    var authorizations = tokenStore.FindAsync(match, match, Statuses.Revoked, null, CancellationToken.None);
    var matchCount = 0;
    await foreach (var authorization in authorizations)
    {
      Assert.Equal(Statuses.Revoked, authorization.Status);
      Assert.NotNull(authorization.TTL);
      matchCount++;
    }
    Assert.Equal(1, matchCount);
  }

  [Fact]
  public async Task Should_RevokeAllMatches_When_RevokingByApplicationId()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    var status = Statuses.Valid;
    var suffix = Guid.NewGuid().ToString();

    foreach (var index in Enumerable.Range(0, 10))
    {
      await tokenStore.CreateAsync(new OpenIddictDynamoDbToken
      {
        Subject = $"{index}{suffix}",
        ApplicationId = $"{index}{suffix}",
        Status = status,
      }, CancellationToken.None);
    }

    // Act
    var match = $"{5}{suffix}";
    var revokeCount = await tokenStore.RevokeByApplicationIdAsync(
      match,
      CancellationToken.None);

    // Assert
    Assert.Equal(1, revokeCount);
    var authorizations = tokenStore.FindAsync(match, match, Statuses.Revoked, null, CancellationToken.None);
    var matchCount = 0;
    await foreach (var authorization in authorizations)
    {
      Assert.Equal(Statuses.Revoked, authorization.Status);
      Assert.NotNull(authorization.TTL);
      matchCount++;
    }
    Assert.Equal(1, matchCount);
  }

  [Fact]
  public async Task Should_RevokeAllMatches_When_RevokingBySubject()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    var status = Statuses.Valid;
    var suffix = Guid.NewGuid().ToString();

    foreach (var index in Enumerable.Range(0, 10))
    {
      await tokenStore.CreateAsync(new OpenIddictDynamoDbToken
      {
        Subject = $"{index}{suffix}",
        ApplicationId = $"{index}{suffix}",
        Status = status,
      }, CancellationToken.None);
    }

    // Act
    var match = $"{5}{suffix}";
    var revokeCount = await tokenStore.RevokeBySubjectAsync(
      match,
      CancellationToken.None);

    // Assert
    Assert.Equal(1, revokeCount);
    var authorizations = tokenStore.FindAsync(match, match, Statuses.Revoked, null, CancellationToken.None);
    var matchCount = 0;
    await foreach (var authorization in authorizations)
    {
      Assert.Equal(Statuses.Revoked, authorization.Status);
      Assert.NotNull(authorization.TTL);
      matchCount++;
    }
    Assert.Equal(1, matchCount);
  }
}
