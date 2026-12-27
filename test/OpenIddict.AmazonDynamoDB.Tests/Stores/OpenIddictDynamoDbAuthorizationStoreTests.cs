using System.Collections.Immutable;
using System.Text.Json;
using Amazon.DynamoDBv2;
using Amazon.DynamoDBv2.DataModel;
using OpenIddict.Abstractions;
using static OpenIddict.Abstractions.OpenIddictConstants;

namespace OpenIddict.AmazonDynamoDB.Tests;

[Collection(Constants.DatabaseCollection)]
public class OpenIddictDynamoDbAuthorizationStoreTests(DatabaseFixture fixture)
{
  public readonly IAmazonDynamoDB _client = fixture.Client;

  [Fact]
  public void Should_ThrowArgumentNullException_When_OptionsIsNotSet()
  {
    // Arrange, Act & Assert
    var exception = Assert.Throws<ArgumentNullException>(() =>
      new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(null!));

    Assert.Equal("optionsMonitor", exception.ParamName);
  }

  [Fact]
  public void Should_ThrowArgumentNullException_When_DatabaseIsNotSet()
  {
    // Arrange, Act & Assert
    var exception = Assert.Throws<ArgumentNullException>(() =>
      new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(TestUtils.GetOptions(new())));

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
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options, _client);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options, _client);

    // Act
    var authorization = new OpenIddictDynamoDbAuthorization();
    await authorizationStore.CreateAsync(authorization, CancellationToken.None);

    // Assert
    var databaseToken = await context.LoadAsync<OpenIddictDynamoDbAuthorization>(
      authorization.PartitionKey, authorization.SortKey);
    Assert.NotNull(databaseToken);
  }

  [Fact]
  public async Task Should_IncreaseCount_When_CountingAuthorizationsAfterCreatingOne()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var authorization = new OpenIddictDynamoDbAuthorization();
    var beforeCount = await authorizationStore.CountAsync(CancellationToken.None);
    await authorizationStore.CreateAsync(authorization, CancellationToken.None);

    // Act
    var count = await authorizationStore.CountAsync(CancellationToken.None);

    // Assert
    Assert.Equal(beforeCount + 1, count);
  }

  [Fact]
  public async Task Should_ThrowNotSupported_When_TryingToCountBasedOnLinq()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<NotSupportedException>(async () =>
      await authorizationStore.CountAsync<int>(default!, CancellationToken.None));
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToCreateAuthorizationThatIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
        await authorizationStore.CreateAsync(default!, CancellationToken.None));
    Assert.Equal("authorization", exception.ParamName);
  }

  [Fact]
  public async Task Should_CreateAuthorization_When_AuthorizationIsValid()
  {
    // Arrange
    var context = new DynamoDBContextBuilder()
      .WithDynamoDBClient(() => _client)
      .Build();
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var authorization = new OpenIddictDynamoDbAuthorization
    {
      ApplicationId = Guid.NewGuid().ToString(),
    };

    // Act
    await authorizationStore.CreateAsync(authorization, CancellationToken.None);

    // Assert
    var databaseAuthorization = await context.LoadAsync<OpenIddictDynamoDbAuthorization>(
      authorization.PartitionKey, authorization.SortKey);
    Assert.NotNull(databaseAuthorization);
    Assert.Equal(authorization.ApplicationId, databaseAuthorization.ApplicationId);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToDeleteAuthorizationThatIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
      await authorizationStore.DeleteAsync(default!, CancellationToken.None));
    Assert.Equal("authorization", exception.ParamName);
  }

  [Fact]
  public async Task Should_DeleteAuthorization_When_AuthorizationIsValid()
  {
    // Arrange
    var context = new DynamoDBContextBuilder()
      .WithDynamoDBClient(() => _client)
      .Build();
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var authorization = new OpenIddictDynamoDbAuthorization
    {
      ApplicationId = Guid.NewGuid().ToString(),
    };
    await authorizationStore.CreateAsync(authorization, CancellationToken.None);

    // Act
    await authorizationStore.DeleteAsync(authorization, CancellationToken.None);

    // Assert
    var databaseAuthorization = await context.LoadAsync<OpenIddictDynamoDbAuthorization>(
      authorization.PartitionKey, authorization.SortKey);
    Assert.Null(databaseAuthorization);
  }

  [Fact]
  public async Task Should_ThrowNotSupported_When_TryingToListBasedOnLinq()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    Assert.Throws<NotSupportedException>(() =>
      authorizationStore.ListAsync<int, int>(default!, default, CancellationToken.None));
  }

  [Fact]
  public async Task Should_OnlyListAuthorizations_When_TableContainsOtherItems()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    await authorizationStore.CreateAsync(new OpenIddictDynamoDbAuthorization(), CancellationToken.None);
    await authorizationStore.CreateAsync(new OpenIddictDynamoDbAuthorization(), CancellationToken.None);
    await authorizationStore.CreateAsync(new OpenIddictDynamoDbAuthorization(), CancellationToken.None);
    await new OpenIddictDynamoDbApplicationStore<OpenIddictDynamoDbApplication>(options).CreateAsync(new()
    {
      RedirectUris = ["https://example.com/callback"],
    }, CancellationToken.None);

    // Act
    var items = await TestUtils.ToListAsync(authorizationStore.ListAsync(default, default, CancellationToken.None));
    var page = await TestUtils.ToListAsync(authorizationStore.ListAsync(3, default, CancellationToken.None));

    // Assert
    Assert.Equal(await TestUtils.CountItemsAsync(_client, "AUTHORIZATION#", "#AUTHORIZATION#"), items.Count);
    Assert.Equal(3, page.Count);
    Assert.All(page, x => Assert.Contains(items, y => y.Id == x.Id));
  }

  [Fact]
  public async Task Should_ListEveryAuthorization_When_ItemCountOfTableIsOutdated()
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
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    await authorizationStore.CreateAsync(new OpenIddictDynamoDbAuthorization(), CancellationToken.None);
    await authorizationStore.CreateAsync(new OpenIddictDynamoDbAuthorization(), CancellationToken.None);
    await authorizationStore.CreateAsync(new OpenIddictDynamoDbAuthorization(), CancellationToken.None);

    // Act
    var items = await TestUtils.ToListAsync(authorizationStore.ListAsync(default, default, CancellationToken.None));

    // Assert
    Assert.Equal(await TestUtils.CountItemsAsync(_client, "AUTHORIZATION#", "#AUTHORIZATION#"), items.Count);
  }

  [Fact]
  public async Task Should_UseConsistentRead_When_FindingAuthorizationById()
  {
    // Arrange, the concurrency token of a stale item would make the next update fail
    var client = new RecordingDynamoDbClient();
    var recorder = client;
    var options = TestUtils.GetOptions(new() { Database = client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var item = new OpenIddictDynamoDbAuthorization();
    await authorizationStore.CreateAsync(item, CancellationToken.None);
    recorder.Requests.Clear();

    // Act
    var found = await authorizationStore.FindByIdAsync(item.Id, CancellationToken.None);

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
  public async Task Should_ReturnList_When_ListingAuthorizations()
  {
    // Arrange
    var context = new DynamoDBContextBuilder()
      .WithDynamoDBClient(() => _client)
      .Build();
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    var authorizationCount = 10;
    var authorizationIds = new List<string>();
    foreach (var index in Enumerable.Range(0, authorizationCount))
    {
      var authorization = new OpenIddictDynamoDbAuthorization
      {
        Subject = index.ToString(),
      };
      await authorizationStore.CreateAsync(authorization, CancellationToken.None);
      authorizationIds.Add(authorization.Id);
    }

    // Act
    var authorizations = authorizationStore.ListAsync(default, default, CancellationToken.None);

    // Assert
    var matchedAuthorizations = new List<OpenIddictDynamoDbAuthorization>();
    await foreach (var authorization in authorizations)
    {
      matchedAuthorizations.Add(authorization);
    }
    Assert.True(matchedAuthorizations.Count >= authorizationCount);
    Assert.False(authorizationIds.Except(matchedAuthorizations.Select(x => x.Id)).Any());
  }

  [Fact]
  public async Task Should_ReturnFirstFive_When_ListingAuthorizationsWithCount()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    foreach (var index in Enumerable.Range(0, 10))
    {
      await authorizationStore.CreateAsync(new OpenIddictDynamoDbAuthorization
      {
        Subject = index.ToString(),
      }, CancellationToken.None);
    }

    // Act
    var expectedCount = 5;
    var authorizations = authorizationStore.ListAsync(expectedCount, default, CancellationToken.None);

    // Assert
    var matchedAuthorizations = new List<OpenIddictDynamoDbAuthorization>();
    await foreach (var authorization in authorizations)
    {
      matchedAuthorizations.Add(authorization);
    }
    Assert.Equal(expectedCount, matchedAuthorizations.Count);
  }

  [Fact]
  public async Task Should_ReturnLastFive_When_ListingAuthorizationsWithCountAndOffset()
  {
    // Arrange
    var context = new DynamoDBContextBuilder()
      .WithDynamoDBClient(() => _client)
      .Build();
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    foreach (var index in Enumerable.Range(0, 10))
    {
      await authorizationStore.CreateAsync(new OpenIddictDynamoDbAuthorization
      {
        Subject = index.ToString(),
      }, CancellationToken.None);
    }

    // Act
    var expectedCount = 5;

    // Need to fetch first page to be able to fetch second
    var first = authorizationStore.ListAsync(expectedCount, default, CancellationToken.None);
    var firstAuthorizations = new List<OpenIddictDynamoDbAuthorization>();
    await foreach (var authorization in first)
    {
      firstAuthorizations.Add(authorization);
    }

    var authorizations = authorizationStore.ListAsync(expectedCount, expectedCount, CancellationToken.None);

    // Assert
    var matchedAuthorizations = new List<OpenIddictDynamoDbAuthorization>();
    await foreach (var authorization in authorizations)
    {
      matchedAuthorizations.Add(authorization);
    }
    Assert.Equal(expectedCount, matchedAuthorizations.Count);
    Assert.Empty(firstAuthorizations.Select(x => x.Id).Intersect(matchedAuthorizations.Select(x => x.Id)));
  }

  [Fact]
  public async Task Should_ThrowNotSupported_When_TryingToFetchWithOffsetWithoutFirstFetchingPreviousPages()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    Assert.Throws<NotSupportedException>(() =>
      authorizationStore.ListAsync(5, 5, CancellationToken.None));
  }

  [Fact]
  public async Task Should_ThrowException_When_ToUpdateAuthorizationThatIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
      await authorizationStore.UpdateAsync(default!, CancellationToken.None));
    Assert.Equal("authorization", exception.ParamName);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToUpdateAuthorizationThatDoesntExist()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    await Assert.ThrowsAsync<OpenIddictExceptions.ConcurrencyException>(async () =>
      await authorizationStore.UpdateAsync(new OpenIddictDynamoDbAuthorization(), CancellationToken.None));
  }

  [Fact]
  public async Task Should_AllowOnlyOneUpdate_When_UpdatingAuthorizationConcurrently()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var authorization = new OpenIddictDynamoDbAuthorization();
    await authorizationStore.CreateAsync(authorization, CancellationToken.None);
    var copies = new List<OpenIddictDynamoDbAuthorization>();
    for (var index = 0; index < 5; index++)
    {
      copies.Add((await authorizationStore.FindByIdAsync(authorization.Id, CancellationToken.None))!);
    }

    // Act
    var results = await Task.WhenAll(copies.Select(async x =>
    {
      try
      {
        await authorizationStore.UpdateAsync(x, CancellationToken.None);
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
  public async Task Should_KeepConcurrencyToken_When_AuthorizationUpdateFails()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var authorization = new OpenIddictDynamoDbAuthorization();
    await authorizationStore.CreateAsync(authorization, CancellationToken.None);
    var staleConcurrencyToken = Guid.NewGuid().ToString();
    authorization.ConcurrencyToken = staleConcurrencyToken;

    // Act
    await Assert.ThrowsAsync<OpenIddictExceptions.ConcurrencyException>(async () =>
      await authorizationStore.UpdateAsync(authorization, CancellationToken.None));

    // Assert
    Assert.Equal(staleConcurrencyToken, authorization.ConcurrencyToken);
  }

  [Fact]
  public async Task Should_CountEveryAuthorization_When_CreatedConcurrently()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var beforeCount = await authorizationStore.CountAsync(CancellationToken.None);

    // Act
    await Task.WhenAll(Enumerable.Range(0, 10)
      .Select(_ => authorizationStore.CreateAsync(new OpenIddictDynamoDbAuthorization(), CancellationToken.None).AsTask()));

    // Assert
    Assert.Equal(beforeCount + 10, await authorizationStore.CountAsync(CancellationToken.None));
  }

  [Fact]
  public async Task Should_ThrowException_When_ConcurrencyTokenHasChanged()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var authorization = new OpenIddictDynamoDbAuthorization();
    await authorizationStore.CreateAsync(authorization, CancellationToken.None);

    // Act & Assert
    authorization.ConcurrencyToken = Guid.NewGuid().ToString();
    await Assert.ThrowsAsync<OpenIddictExceptions.ConcurrencyException>(async () =>
      await authorizationStore.UpdateAsync(authorization, CancellationToken.None));
  }

  [Fact]
  public async Task Should_UpdateAuthorization_When_AuthorizationIsValid()
  {
    // Arrange
    var context = new DynamoDBContextBuilder()
      .WithDynamoDBClient(() => _client)
      .Build();
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var authorization = new OpenIddictDynamoDbAuthorization();
    await authorizationStore.CreateAsync(authorization, CancellationToken.None);

    // Act
    authorization.Subject = "testing-to-update";
    await authorizationStore.UpdateAsync(authorization, CancellationToken.None);

    // Assert
    var databaseAuthorization = await context.LoadAsync<OpenIddictDynamoDbAuthorization>(
      authorization.PartitionKey, authorization.SortKey);
    Assert.NotNull(databaseAuthorization);
    Assert.Equal(databaseAuthorization.Subject, authorization.Subject);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToSetTypeAndAuthorizationIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
      await authorizationStore.SetTypeAsync(default!, default, CancellationToken.None));
    Assert.Equal("authorization", exception.ParamName);
  }

  [Fact]
  public async Task Should_SetType_When_AuthorizationIsValid()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var authorization = new OpenIddictDynamoDbAuthorization();

    // Act
    var type = "SomeType";
    await authorizationStore.SetTypeAsync(authorization, type, CancellationToken.None);

    // Assert
    Assert.Equal(type, authorization.Type);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToSetSubjectAndAuthorizationIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
      await authorizationStore.SetSubjectAsync(default!, default, CancellationToken.None));
    Assert.Equal("authorization", exception.ParamName);
  }

  [Fact]
  public async Task Should_SetSubject_When_AuthorizationIsValid()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var authorization = new OpenIddictDynamoDbAuthorization();

    // Act
    var subject = "SomeSubject";
    await authorizationStore.SetSubjectAsync(authorization, subject, CancellationToken.None);

    // Assert
    Assert.Equal(subject, authorization.Subject);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToSetStatusAndAuthorizationIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
      await authorizationStore.SetStatusAsync(default!, default, CancellationToken.None));
    Assert.Equal("authorization", exception.ParamName);
  }

  [Fact]
  public async Task Should_SetStatus_When_AuthorizationIsValid()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var authorization = new OpenIddictDynamoDbAuthorization();

    // Act
    var status = "SomeStatus";
    await authorizationStore.SetStatusAsync(authorization, status, CancellationToken.None);

    // Assert
    Assert.Equal(status, authorization.Status);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToSetScopesAndAuthorizationIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
      await authorizationStore.SetScopesAsync(default!, default!, CancellationToken.None));
    Assert.Equal("authorization", exception.ParamName);
  }

  [Fact]
  public async Task Should_SetNull_When_SetEmptyListAsScopes()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var authorization = new OpenIddictDynamoDbAuthorization();
    await authorizationStore.CreateAsync(authorization, CancellationToken.None);

    // Act
    await authorizationStore.SetScopesAsync(
      authorization,
      default,
      CancellationToken.None);

    // Assert
    Assert.Null(authorization.Scopes);
  }

  [Fact]
  public async Task Should_SetScopes_When_SettingScopes()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var authorization = new OpenIddictDynamoDbAuthorization();
    await authorizationStore.CreateAsync(authorization, CancellationToken.None);

    // Act
    var redirectUris = new List<string>
    {
      "something",
      "other",
      "some_more",
    };
    await authorizationStore.SetScopesAsync(
      authorization,
      redirectUris.ToImmutableArray(),
      CancellationToken.None);

    // Assert
    Assert.NotNull(authorization.Scopes);
    Assert.Equal(3, authorization.Scopes!.Count);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToSetPropertiesAndAuthorizationIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
      await authorizationStore.SetPropertiesAsync(default!, default!, CancellationToken.None));
    Assert.Equal("authorization", exception.ParamName);
  }

  [Fact]
  public async Task Should_SetNull_When_SetEmptyListAsProperties()
  {
    // Arrange
    var context = new DynamoDBContextBuilder()
      .WithDynamoDBClient(() => _client)
      .Build();
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var authorization = new OpenIddictDynamoDbAuthorization();
    await authorizationStore.CreateAsync(authorization, CancellationToken.None);

    // Act
    await authorizationStore.SetPropertiesAsync(
      authorization,
      default!,
      CancellationToken.None);

    // Assert
    Assert.Null(authorization.Properties);
  }

  [Fact]
  public async Task Should_SetProperties_When_SettingProperties()
  {
    // Arrange
    var context = new DynamoDBContextBuilder()
      .WithDynamoDBClient(() => _client)
      .Build();
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var authorization = new OpenIddictDynamoDbAuthorization();
    await authorizationStore.CreateAsync(authorization, CancellationToken.None);

    // Act
    var properties = new Dictionary<string, JsonElement>
    {
      { "Test", JsonDocument.Parse("{ \"Test\": true }").RootElement },
      { "Testing", JsonDocument.Parse("{ \"Test\": true }").RootElement },
      { "Testicles", JsonDocument.Parse("{ \"Test\": true }").RootElement },
    };
    await authorizationStore.SetPropertiesAsync(
      authorization,
      properties.ToImmutableDictionary(x => x.Key, x => x.Value),
      CancellationToken.None);

    // Assert
    Assert.NotNull(authorization.Properties);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToGetPropertiesAndAuthorizationIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
      await authorizationStore.GetPropertiesAsync(default!, CancellationToken.None));
    Assert.Equal("authorization", exception.ParamName);
  }

  [Fact]
  public async Task Should_ReturnEmptyDictionary_When_PropertiesIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var authorization = new OpenIddictDynamoDbAuthorization();
    await authorizationStore.CreateAsync(authorization, CancellationToken.None);

    // Act
    var properties = await authorizationStore.GetPropertiesAsync(
      authorization,
      CancellationToken.None);

    // Assert
    Assert.Empty(properties);
  }

  [Fact]
  public async Task Should_ReturnNonEmptyDictionary_When_PropertiesExists()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var authorization = new OpenIddictDynamoDbAuthorization
    {
      Properties = "{ \"Test\": { \"Something\": true }, \"Testing\": { \"Something\": true }, \"Testicles\": { \"Something\": true } }",
    };
    await authorizationStore.CreateAsync(authorization, CancellationToken.None);

    // Act
    var properties = await authorizationStore.GetPropertiesAsync(
      authorization,
      CancellationToken.None);

    // Assert
    Assert.NotNull(properties);
    Assert.Equal(3, properties.Count);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToSetCreationDateAndAuthorizationIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
      await authorizationStore.SetCreationDateAsync(default!, default, CancellationToken.None));
    Assert.Equal("authorization", exception.ParamName);
  }

  [Fact]
  public async Task Should_SetCreationDate_When_AuthorizationIsValid()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var authorization = new OpenIddictDynamoDbAuthorization();

    // Act
    var creationDate = DateTimeOffset.Now;
    await authorizationStore.SetCreationDateAsync(authorization, creationDate, CancellationToken.None);

    // Assert
    Assert.Equal(creationDate.UtcDateTime, authorization.CreationDate);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToSetApplicationIdAndAuthorizationIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
      await authorizationStore.SetApplicationIdAsync(default!, default, CancellationToken.None));
    Assert.Equal("authorization", exception.ParamName);
  }

  [Fact]
  public async Task Should_SetApplicationId_When_AuthorizationIsValid()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var authorization = new OpenIddictDynamoDbAuthorization();

    // Act
    var applicationId = Guid.NewGuid().ToString();
    await authorizationStore.SetApplicationIdAsync(authorization, applicationId, CancellationToken.None);

    // Assert
    Assert.Equal(applicationId, authorization.ApplicationId);
  }

  [Fact]
  public async Task Should_ReturnNewApplication_When_CallingInstantiate()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act
    var authorization = await authorizationStore.InstantiateAsync(CancellationToken.None);

    // Assert
    Assert.IsType<OpenIddictDynamoDbAuthorization>(authorization);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToGetTypeAndAuthorizationIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
      await authorizationStore.GetTypeAsync(default!, CancellationToken.None));
    Assert.Equal("authorization", exception.ParamName);
  }

  [Fact]
  public async Task Should_ReturnType_When_AuthorizationIsValid()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var authorization = new OpenIddictDynamoDbAuthorization
    {
      Type = "SomeType",
    };
    await authorizationStore.CreateAsync(authorization, CancellationToken.None);

    // Act
    var type = await authorizationStore.GetTypeAsync(authorization, CancellationToken.None);

    // Assert
    Assert.NotNull(type);
    Assert.Equal(authorization.Type, type);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToGetSubjectAndAuthorizationIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
      await authorizationStore.GetSubjectAsync(default!, CancellationToken.None));
    Assert.Equal("authorization", exception.ParamName);
  }

  [Fact]
  public async Task Should_ReturnSubject_When_AuthorizationIsValid()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var authorization = new OpenIddictDynamoDbAuthorization
    {
      Subject = "SomeSubject",
    };
    await authorizationStore.CreateAsync(authorization, CancellationToken.None);

    // Act
    var subject = await authorizationStore.GetSubjectAsync(authorization, CancellationToken.None);

    // Assert
    Assert.NotNull(subject);
    Assert.Equal(authorization.Subject, subject);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToGetStatusAndAuthorizationIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
      await authorizationStore.GetStatusAsync(default!, CancellationToken.None));
    Assert.Equal("authorization", exception.ParamName);
  }

  [Fact]
  public async Task Should_ReturnStatus_When_AuthorizationIsValid()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var authorization = new OpenIddictDynamoDbAuthorization
    {
      Status = "SomeStatus",
    };
    await authorizationStore.CreateAsync(authorization, CancellationToken.None);

    // Act
    var subject = await authorizationStore.GetStatusAsync(authorization, CancellationToken.None);

    // Assert
    Assert.NotNull(subject);
    Assert.Equal(authorization.Status, subject);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToGetIdAndAuthorizationIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
      await authorizationStore.GetIdAsync(default!, CancellationToken.None));
    Assert.Equal("authorization", exception.ParamName);
  }

  [Fact]
  public async Task Should_ReturnId_When_AuthorizationIsValid()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var authorization = new OpenIddictDynamoDbAuthorization
    {
      Id = Guid.NewGuid().ToString(),
    };
    await authorizationStore.CreateAsync(authorization, CancellationToken.None);

    // Act
    var id = await authorizationStore.GetIdAsync(authorization, CancellationToken.None);

    // Assert
    Assert.NotNull(id);
    Assert.Equal(authorization.Id, id);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToGetCreationDateAndAuthorizationIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
      await authorizationStore.GetCreationDateAsync(default!, CancellationToken.None));
    Assert.Equal("authorization", exception.ParamName);
  }

  [Fact]
  public async Task Should_ReturnCreationDate_When_AuthorizationIsValid()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var authorization = new OpenIddictDynamoDbAuthorization
    {
      CreationDate = DateTime.Now,
    };
    await authorizationStore.CreateAsync(authorization, CancellationToken.None);

    // Act
    var creationDate = await authorizationStore.GetCreationDateAsync(authorization, CancellationToken.None);

    // Assert
    Assert.NotNull(creationDate);
    Assert.Equal(authorization.CreationDate, creationDate);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToGetApplicationIdAndAuthorizationIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
      await authorizationStore.GetApplicationIdAsync(default!, CancellationToken.None));
    Assert.Equal("authorization", exception.ParamName);
  }

  [Fact]
  public async Task Should_ReturnApplicationId_When_AuthorizationIsValid()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var authorization = new OpenIddictDynamoDbAuthorization
    {
      ApplicationId = Guid.NewGuid().ToString(),
    };
    await authorizationStore.CreateAsync(authorization, CancellationToken.None);

    // Act
    var applicationId = await authorizationStore.GetApplicationIdAsync(authorization, CancellationToken.None);

    // Assert
    Assert.NotNull(applicationId);
    Assert.Equal(authorization.ApplicationId, applicationId);
  }

  [Fact]
  public async Task Should_ThrowNotSupported_When_TryingToGetBasedOnLinq()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<NotSupportedException>(async () =>
      await authorizationStore.GetAsync<int, int>(default!, default!, CancellationToken.None));
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToGetScopesAndAuthorizationIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
      await authorizationStore.GetScopesAsync(default!, CancellationToken.None));
    Assert.Equal("authorization", exception.ParamName);
  }

  [Fact]
  public async Task Should_ReturnEmptyList_When_AuthorizationDoesntHaveAnyScopes()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var authorization = new OpenIddictDynamoDbAuthorization();
    await authorizationStore.CreateAsync(authorization, CancellationToken.None);

    // Act
    var postLogoutScopes = await authorizationStore.GetScopesAsync(authorization, CancellationToken.None);

    // Assert
    Assert.Empty(postLogoutScopes);
  }

  [Fact]
  public async Task Should_ReturnScopes_When_AuthorizationHasScopes()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var authorization = new OpenIddictDynamoDbAuthorization
    {
      Scopes =
      [
        "get",
        "set",
        "delete",
      ],
    };
    await authorizationStore.CreateAsync(authorization, CancellationToken.None);

    // Act
    var redirectUris = await authorizationStore.GetScopesAsync(authorization, CancellationToken.None);

    // Assert
    Assert.Equal(3, redirectUris.Length);
  }

  [Fact]
  public async Task Should_OnlyReturnAuthorizations_When_SubjectAndApplicationAlsoHaveTokens()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = await CreateAuthorizationStore();
    var application = new OpenIddictDynamoDbApplication { RedirectUris = ["https://example.com/callback"] };
    await new OpenIddictDynamoDbApplicationStore<OpenIddictDynamoDbApplication>(options).CreateAsync(application, CancellationToken.None);
    var subject = $"subject-{Guid.NewGuid()}";
    await new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options).CreateAsync(new()
    {
      Subject = subject,
      ApplicationId = application.Id,
      Status = Statuses.Valid,
      Type = AuthorizationTypes.AdHoc,
    }, CancellationToken.None);
    await CreateAuthorization(authorizationStore, subject, application.Id, Statuses.Valid, AuthorizationTypes.AdHoc, ["a"]);

    // Act
    var bySubject = await TestUtils.ToListAsync(authorizationStore.FindBySubjectAsync(subject, CancellationToken.None));
    var byApplication = await TestUtils.ToListAsync(authorizationStore.FindByApplicationIdAsync(application.Id, CancellationToken.None));
    var byFilters = await TestUtils.ToListAsync(authorizationStore.FindAsync(
      subject, application.Id, Statuses.Valid, AuthorizationTypes.AdHoc, null, CancellationToken.None));
    var authorizationCount = await TestUtils.CountItemsAsync(_client, "AUTHORIZATION#", "#AUTHORIZATION#");
    var revoked = await authorizationStore.RevokeBySubjectAsync(subject, CancellationToken.None);

    // Assert
    Assert.Single(bySubject);
    Assert.Single(byApplication);
    Assert.Single(byFilters);
    Assert.Equal(1, revoked);
    Assert.Equal(authorizationCount, await TestUtils.CountItemsAsync(_client, "AUTHORIZATION#", "#AUTHORIZATION#"));
  }

  [Fact]
  public async Task Should_FilterByStatus_When_FindingAuthorizationsWithoutClient()
  {
    // Arrange
    var authorizationStore = await CreateAuthorizationStore();
    var subject = $"subject-{Guid.NewGuid()}";
    await CreateAuthorization(authorizationStore, subject, "application-a", Statuses.Valid, AuthorizationTypes.AdHoc, ["a"]);
    await CreateAuthorization(authorizationStore, subject, "application-b", Statuses.Valid, AuthorizationTypes.AdHoc, ["a"]);
    await CreateAuthorization(authorizationStore, subject, "application-a", Statuses.Revoked, AuthorizationTypes.AdHoc, ["a"]);

    // Act
    var authorizations = await TestUtils.ToListAsync(authorizationStore.FindAsync(
      subject, null, Statuses.Valid, null, null, CancellationToken.None));

    // Assert
    Assert.Equal(2, authorizations.Count);
    Assert.All(authorizations, x => Assert.Equal(Statuses.Valid, x.Status));
  }

  [Fact]
  public async Task Should_FilterByScopes_When_FindingAuthorizationsWithoutClientStatusOrType()
  {
    // Arrange
    var authorizationStore = await CreateAuthorizationStore();
    var subject = $"subject-{Guid.NewGuid()}";
    await CreateAuthorization(authorizationStore, subject, "application-a", Statuses.Valid, AuthorizationTypes.AdHoc, ["a", "b"]);
    await CreateAuthorization(authorizationStore, subject, "application-b", Statuses.Revoked, AuthorizationTypes.Permanent, ["b"]);
    await CreateAuthorization(authorizationStore, subject, "application-a", Statuses.Valid, AuthorizationTypes.AdHoc, ["a"]);

    // Act
    var authorizations = await TestUtils.ToListAsync(authorizationStore.FindAsync(
      subject, null, null, null, ["b"], CancellationToken.None));

    // Assert
    Assert.Equal(2, authorizations.Count);
    Assert.All(authorizations, x => Assert.Contains("b", x.Scopes!));
  }

  [Fact]
  public async Task Should_FilterByClient_When_FindingAuthorizationsWithoutSubject()
  {
    // Arrange
    var authorizationStore = await CreateAuthorizationStore();
    var client = $"application-{Guid.NewGuid()}";
    await CreateAuthorization(authorizationStore, "subject-a", client, Statuses.Valid, AuthorizationTypes.AdHoc, ["a"]);
    await CreateAuthorization(authorizationStore, "subject-b", client, Statuses.Valid, AuthorizationTypes.Permanent, ["a"]);
    await CreateAuthorization(authorizationStore, "subject-a", $"application-{Guid.NewGuid()}", Statuses.Valid, AuthorizationTypes.AdHoc, ["a"]);

    // Act
    var authorizations = await TestUtils.ToListAsync(authorizationStore.FindAsync(
      null, client, null, null, null, CancellationToken.None));
    var permanent = await TestUtils.ToListAsync(authorizationStore.FindAsync(
      null, client, null, AuthorizationTypes.Permanent, null, CancellationToken.None));

    // Assert
    Assert.Equal(2, authorizations.Count);
    Assert.All(authorizations, x => Assert.Equal(client, x.ApplicationId));
    Assert.Equal("subject-b", Assert.Single(permanent).Subject);
  }

  [Fact]
  public async Task Should_MatchClientExactly_When_FindingAuthorizations()
  {
    // Arrange
    var authorizationStore = await CreateAuthorizationStore();
    var subject = $"subject-{Guid.NewGuid()}";
    await CreateAuthorization(authorizationStore, subject, "application-1", Statuses.Valid, AuthorizationTypes.AdHoc, ["a"]);
    await CreateAuthorization(authorizationStore, subject, "application-10", Statuses.Valid, AuthorizationTypes.AdHoc, ["a"]);

    // Act
    var authorizations = await TestUtils.ToListAsync(authorizationStore.FindAsync(
      subject, "application-1", null, null, null, CancellationToken.None));

    // Assert
    Assert.Equal("application-1", Assert.Single(authorizations).ApplicationId);
  }

  private async Task<OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>> CreateAuthorizationStore()
  {
    var options = TestUtils.GetOptions(new() { Database = _client });
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    return new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
  }

  private static async Task CreateAuthorization(
    OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization> authorizationStore,
    string subject,
    string applicationId,
    string status,
    string type,
    List<string> scopes) => await authorizationStore.CreateAsync(new OpenIddictDynamoDbAuthorization
    {
      Subject = subject,
      ApplicationId = applicationId,
      Status = status,
      Type = type,
      Scopes = scopes,
    }, CancellationToken.None);

  [Fact]
  public async Task Should_ReturnEmptyList_When_FindingAuthorizationsWithNoMatch()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act
    var authorizations = authorizationStore.FindAsync("test", "test", null, null, null, CancellationToken.None);

    // Assert
    var matchedAuthorizations = new List<OpenIddictDynamoDbAuthorization>();
    await foreach (var authorization in authorizations)
    {
      matchedAuthorizations.Add(authorization);
    }
    Assert.Empty(matchedAuthorizations);
  }

  [Fact]
  public async Task Should_ReturnListAll_When_FindingTokensWithoutParameters()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    var suffix = Guid.NewGuid().ToString();
    var count = 10;

    foreach (var index in Enumerable.Range(0, count))
    {
      await authorizationStore.CreateAsync(new OpenIddictDynamoDbAuthorization
      {
        Subject = $"{index}-{suffix}",
        ApplicationId = index.ToString(),
      }, CancellationToken.None);
    }

    // Act
    var authorizations = authorizationStore.FindAsync(null, null, null, null, null, CancellationToken.None);

    // Assert
    var matchedAuthorizations = new List<OpenIddictDynamoDbAuthorization>();
    await foreach (var authorization in authorizations)
    {
      if (authorization.Subject?.EndsWith(suffix) == true)
      {
        matchedAuthorizations.Add(authorization);
      }
    }
    Assert.Equal(count, matchedAuthorizations.Count);
  }

  [Fact]
  public async Task Should_ReturnListOffOne_When_FindingAuthorizationsWithMatch()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    var uniqueKey = Guid.NewGuid().ToString();
    foreach (var index in Enumerable.Range(0, 10))
    {
      await authorizationStore.CreateAsync(new OpenIddictDynamoDbAuthorization
      {
        Subject = $"{index}-{uniqueKey}",
        ApplicationId = $"{index}-{uniqueKey}",
      }, CancellationToken.None);
    }

    // Act
    var authorizations = authorizationStore
      .FindAsync($"5-{uniqueKey}", $"5-{uniqueKey}", null, null, null, CancellationToken.None);

    // Assert
    var matchedAuthorizations = new List<OpenIddictDynamoDbAuthorization>();
    await foreach (var authorization in authorizations)
    {
      matchedAuthorizations.Add(authorization);
    }
    Assert.Single(matchedAuthorizations);
  }

  [Fact]
  public async Task Should_ReturnListOffOne_When_FindingAuthorizationsWithStatusMatch()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    var status = "some-status";
    foreach (var index in Enumerable.Range(0, 10))
    {
      await authorizationStore.CreateAsync(new OpenIddictDynamoDbAuthorization
      {
        Subject = index.ToString(),
        ApplicationId = index.ToString(),
        Status = status,
      }, CancellationToken.None);
    }

    // Act
    var authorizations = authorizationStore.FindAsync("5", "5", status, null, null, CancellationToken.None);

    // Assert
    var matchedAuthorizations = new List<OpenIddictDynamoDbAuthorization>();
    await foreach (var authorization in authorizations)
    {
      matchedAuthorizations.Add(authorization);
    }
    Assert.Single(matchedAuthorizations);
  }

  [Fact]
  public async Task Should_ReturnListOffOne_When_FindingAuthorizationsWithTypeMatch()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    var status = "some-status";
    var type = "some-type";
    foreach (var index in Enumerable.Range(0, 10))
    {
      await authorizationStore.CreateAsync(new OpenIddictDynamoDbAuthorization
      {
        Subject = index.ToString(),
        ApplicationId = index.ToString(),
        Status = status,
        Type = type,
      }, CancellationToken.None);
    }

    // Act
    var authorizations = authorizationStore.FindAsync("5", "5", status, type, null, CancellationToken.None);

    // Assert
    var matchedAuthorizations = new List<OpenIddictDynamoDbAuthorization>();
    await foreach (var authorization in authorizations)
    {
      matchedAuthorizations.Add(authorization);
    }
    Assert.Single(matchedAuthorizations);
  }

  [Fact]
  public async Task Should_ReturnListOffOne_When_FindingAuthorizationsWithScopesMatch()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    var status = "some-status";
    var type = "some-type";
    var scopes = new List<string> { "get" };
    foreach (var index in Enumerable.Range(0, 10))
    {
      await authorizationStore.CreateAsync(new OpenIddictDynamoDbAuthorization
      {
        Subject = index.ToString(),
        ApplicationId = index.ToString(),
        Status = status,
        Type = type,
        Scopes = scopes,
      }, CancellationToken.None);
    }

    // Act
    var authorizations = authorizationStore.FindAsync(
      "5",
      "5",
      status,
      type,
      scopes.ToImmutableArray(),
      CancellationToken.None);

    // Assert
    var matchedAuthorizations = new List<OpenIddictDynamoDbAuthorization>();
    await foreach (var authorization in authorizations)
    {
      matchedAuthorizations.Add(authorization);
    }
    Assert.Single(matchedAuthorizations);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToFindAuthorizationByApplicationIdAndIdentifierIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = Assert.Throws<ArgumentNullException>(() =>
      authorizationStore.FindByApplicationIdAsync(default!, CancellationToken.None));
    Assert.Equal("identifier", exception.ParamName);
  }

  [Fact]
  public async Task Should_ReturnEmptyList_When_FindingAuthorizationsByApplicationIdWithNoMatch()
  {
    // Arrange
    var context = new DynamoDBContextBuilder()
      .WithDynamoDBClient(() => _client)
      .Build();
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act
    var authorizations = authorizationStore.FindByApplicationIdAsync(
      Guid.NewGuid().ToString(), CancellationToken.None);

    // Assert
    var matchedAuthorizations = new List<OpenIddictDynamoDbAuthorization>();
    await foreach (var authorization in authorizations)
    {
      matchedAuthorizations.Add(authorization);
    }
    Assert.Empty(matchedAuthorizations);
  }

  [Fact]
  public async Task Should_ReturnListOffOne_When_FindingAuthorizationsByApplicationIdWithMatch()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    var applicationId = Guid.NewGuid().ToString();
    var authorizationCount = 10;
    foreach (var index in Enumerable.Range(0, authorizationCount))
    {
      await authorizationStore.CreateAsync(new OpenIddictDynamoDbAuthorization
      {
        Subject = index.ToString(),
        ApplicationId = applicationId,
      }, CancellationToken.None);
    }

    // Act
    var authorizations = authorizationStore.FindByApplicationIdAsync(
      applicationId, CancellationToken.None);

    // Assert
    var matchedAuthorizations = new List<OpenIddictDynamoDbAuthorization>();
    await foreach (var authorization in authorizations)
    {
      matchedAuthorizations.Add(authorization);
    }
    Assert.Equal(authorizationCount, matchedAuthorizations.Count);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToFindAuthorizationBySubjectAndSubjectIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = Assert.Throws<ArgumentNullException>(() =>
      authorizationStore.FindBySubjectAsync(default!, CancellationToken.None));
    Assert.Equal("subject", exception.ParamName);
  }

  [Fact]
  public async Task Should_ReturnEmptyList_When_FindingAuthorizationsBySubjectWithNoMatch()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act
    var authorizations = authorizationStore.FindBySubjectAsync(
      Guid.NewGuid().ToString(), CancellationToken.None);

    // Assert
    var matchedAuthorizations = new List<OpenIddictDynamoDbAuthorization>();
    await foreach (var authorization in authorizations)
    {
      matchedAuthorizations.Add(authorization);
    }
    Assert.Empty(matchedAuthorizations);
  }

  [Fact]
  public async Task Should_ReturnListOffOne_When_FindingAuthorizationsBySubjectWithMatch()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    var subject = Guid.NewGuid().ToString();
    var authorizationCount = 10;
    foreach (var index in Enumerable.Range(0, authorizationCount))
    {
      await authorizationStore.CreateAsync(new OpenIddictDynamoDbAuthorization
      {
        ApplicationId = index.ToString(),
        Subject = subject,
      }, CancellationToken.None);
    }

    // Act
    var authorizations = authorizationStore.FindBySubjectAsync(
      subject, CancellationToken.None);

    // Assert
    var matchedAuthorizations = new List<OpenIddictDynamoDbAuthorization>();
    await foreach (var authorization in authorizations)
    {
      matchedAuthorizations.Add(authorization);
    }
    Assert.Equal(authorizationCount, matchedAuthorizations.Count);
  }

  [Fact]
  public async Task Should_ThrowException_When_TryingToFindAuthorizationByIdAndIdentifierIsNull()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    // Act & Assert
    var exception = await Assert.ThrowsAsync<ArgumentNullException>(async () =>
      await authorizationStore.FindByIdAsync(default!, CancellationToken.None));
    Assert.Equal("identifier", exception.ParamName);
  }

  [Fact]
  public async Task Should_ReturnAuthorization_When_FindingAuthorizationsByIdWithMatch()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    var id = Guid.NewGuid().ToString();
    await authorizationStore.CreateAsync(new OpenIddictDynamoDbAuthorization
    {
      Id = id,
    }, CancellationToken.None);

    // Act
    var authorization = await authorizationStore.FindByIdAsync(id, CancellationToken.None);

    // Assert
    Assert.NotNull(authorization);
    Assert.Equal(id, authorization!.Id);
  }

  [Fact]
  public async Task Should_DeleteAllAuthorizations_When_AllHasExpired()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var beforeCount = await authorizationStore.CountAsync(CancellationToken.None);

    foreach (var _ in Enumerable.Range(0, 10))
    {
      await authorizationStore.CreateAsync(new OpenIddictDynamoDbAuthorization
      {
        CreationDate = DateTime.UtcNow.AddDays(-5),
      }, CancellationToken.None);
    }

    // Act
    await authorizationStore.PruneAsync(DateTime.UtcNow.AddDays(-4), CancellationToken.None);

    // Assert
    var count = await authorizationStore.CountAsync(CancellationToken.None);
    Assert.Equal(beforeCount, count);
  }

  [Fact]
  public async Task Should_NotDeleteAnyAuthorizations_When_TheyAreOldButValid()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    await authorizationStore.PruneAsync(DateTime.UtcNow.AddDays(-4), CancellationToken.None);
    var beforeCount = await authorizationStore.CountAsync(CancellationToken.None);

    var numberOfTokens = 10;
    foreach (var _ in Enumerable.Range(0, numberOfTokens))
    {
      await authorizationStore.CreateAsync(new OpenIddictDynamoDbAuthorization
      {
        CreationDate = DateTime.UtcNow.AddDays(-5),
        Status = Statuses.Valid,
      }, CancellationToken.None);
    }

    // Act
    await authorizationStore.PruneAsync(DateTime.UtcNow.AddDays(-4), CancellationToken.None);

    // Assert
    var count = await authorizationStore.CountAsync(CancellationToken.None);
    Assert.Equal(beforeCount + numberOfTokens, count);
  }

  [Fact]
  public async Task Should_DeleteAllAuthorizations_When_TheyAreAdHocAndNoTokens()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var beforeCount = await authorizationStore.CountAsync(CancellationToken.None);

    foreach (var _ in Enumerable.Range(0, 10))
    {
      await authorizationStore.CreateAsync(new OpenIddictDynamoDbAuthorization
      {
        CreationDate = DateTime.UtcNow.AddDays(-5),
        Status = Statuses.Valid,
        Type = AuthorizationTypes.AdHoc,
      }, CancellationToken.None);
    }

    // Act
    await authorizationStore.PruneAsync(DateTime.UtcNow.AddDays(-4), CancellationToken.None);

    // Assert
    var count = await authorizationStore.CountAsync(CancellationToken.None);
    Assert.Equal(beforeCount, count);
  }

  [Fact]
  public async Task Should_NotDeleteAnyAuthorizations_When_TheyAreAdHocAndHaveTokens()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    var tokenStore = new OpenIddictDynamoDbTokenStore<OpenIddictDynamoDbToken>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    var beforeCount = await authorizationStore.CountAsync(CancellationToken.None);
    var authorizationCount = 10;

    foreach (var index in Enumerable.Range(0, authorizationCount))
    {
      var authorization = new OpenIddictDynamoDbAuthorization
      {
        CreationDate = DateTime.UtcNow.AddDays(-5),
        Status = Statuses.Valid,
        Type = AuthorizationTypes.AdHoc,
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
    await authorizationStore.PruneAsync(DateTime.UtcNow.AddDays(-4), CancellationToken.None);

    // Assert
    var count = await authorizationStore.CountAsync(CancellationToken.None);
    Assert.Equal(beforeCount + authorizationCount, count);
  }

  [Fact]
  public async Task Should_DeleteSomeAuthorizations_When_SomeAreOutsideOfTheThresholdRange()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var beforeCount = await authorizationStore.CountAsync(CancellationToken.None);

    foreach (var index in Enumerable.Range(0, 10))
    {
      await authorizationStore.CreateAsync(new OpenIddictDynamoDbAuthorization
      {
        CreationDate = DateTime.UtcNow.AddDays(-index),
        Status = Statuses.Inactive,
      }, CancellationToken.None);
    }

    // Act
    await authorizationStore.PruneAsync(DateTime.UtcNow.AddDays(-5), CancellationToken.None);

    // Assert
    var count = await authorizationStore.CountAsync(CancellationToken.None);
    Assert.Equal(beforeCount + 5, count);
  }

  [Theory]
  [InlineData("application")]
  [InlineData("subject")]
  [InlineData("filters")]
  public async Task Should_ThrowException_When_UpdatingAuthorizationLoadedBeforeItWasRevoked(string revokeBy)
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);
    var authorization = new OpenIddictDynamoDbAuthorization
    {
      Subject = Guid.NewGuid().ToString(),
      ApplicationId = Guid.NewGuid().ToString(),
      Type = AuthorizationTypes.Permanent,
      Status = Statuses.Valid,
    };
    await authorizationStore.CreateAsync(authorization, CancellationToken.None);
    var loaded = await authorizationStore.FindByIdAsync(authorization.Id, CancellationToken.None);

    // Act
    var revoked = revokeBy switch
    {
      "application" => await authorizationStore.RevokeByApplicationIdAsync(authorization.ApplicationId, CancellationToken.None),
      "subject" => await authorizationStore.RevokeBySubjectAsync(authorization.Subject, CancellationToken.None),
      _ => await authorizationStore.RevokeAsync(authorization.Subject, authorization.ApplicationId, null, null, CancellationToken.None),
    };

    // Assert
    Assert.Equal(1, revoked);
    await Assert.ThrowsAsync<OpenIddictExceptions.ConcurrencyException>(async () =>
      await authorizationStore.UpdateAsync(loaded!, CancellationToken.None));
    var stored = await authorizationStore.FindByIdAsync(authorization.Id, CancellationToken.None);
    Assert.Equal(Statuses.Revoked, stored!.Status);
  }

  [Fact]
  public async Task Should_RevokeAllMatches_When_Revoking()
  {
    // Arrange
    var options = TestUtils.GetOptions(new() { Database = _client });
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    var status = "some-status";
    var type = "some-type";
    var suffix = "-revoke-all";
    foreach (var index in Enumerable.Range(0, 10))
    {
      await authorizationStore.CreateAsync(new OpenIddictDynamoDbAuthorization
      {
        Subject = $"{index}{suffix}",
        ApplicationId = $"{index}{suffix}",
        Status = status,
        Type = type,
      }, CancellationToken.None);
    }

    // Act
    var revokeCount = await authorizationStore.RevokeAsync(
      $"5{suffix}",
      $"5{suffix}",
      status,
      type,
      CancellationToken.None);

    // Assert
    Assert.Equal(1, revokeCount);
    var authorizations = authorizationStore.FindAsync($"5{suffix}", $"5{suffix}", Statuses.Revoked, type, null, CancellationToken.None);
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
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    var status = "some-status";
    var type = "some-type";
    var suffix = "-revoke-by-application-id";
    foreach (var index in Enumerable.Range(0, 10))
    {
      await authorizationStore.CreateAsync(new OpenIddictDynamoDbAuthorization
      {
        Subject = $"{index}{suffix}",
        ApplicationId = $"{index}{suffix}",
        Status = status,
        Type = type,
      }, CancellationToken.None);
    }

    // Act
    var revokeCount = await authorizationStore.RevokeByApplicationIdAsync(
      $"5{suffix}",
      CancellationToken.None);

    // Assert
    Assert.Equal(1, revokeCount);
    var authorizations = authorizationStore.FindAsync($"5{suffix}", $"5{suffix}", Statuses.Revoked, type, null, CancellationToken.None);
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
    var authorizationStore = new OpenIddictDynamoDbAuthorizationStore<OpenIddictDynamoDbAuthorization>(options);
    await OpenIddictDynamoDbSetup.EnsureInitializedAsync(options);

    var status = "some-status";
    var type = "some-type";
    var suffix = "-revoke-by-subject";
    foreach (var index in Enumerable.Range(0, 10))
    {
      await authorizationStore.CreateAsync(new OpenIddictDynamoDbAuthorization
      {
        Subject = $"{index}{suffix}",
        ApplicationId = $"{index}{suffix}",
        Status = status,
        Type = type,
      }, CancellationToken.None);
    }

    // Act
    var revokeCount = await authorizationStore.RevokeBySubjectAsync(
      $"5{suffix}",
      CancellationToken.None);

    // Assert
    Assert.Equal(1, revokeCount);
    var authorizations = authorizationStore.FindAsync($"5{suffix}", $"5{suffix}", Statuses.Revoked, type, null, CancellationToken.None);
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
