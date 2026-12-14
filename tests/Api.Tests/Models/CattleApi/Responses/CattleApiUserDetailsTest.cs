// <copyright file="CattleApiUserDetailsTest.cs" company="Defra">
// Copyright (c) Defra. All rights reserved.
// </copyright>

namespace Defra.Livestock.Be4Fe.Api.Tests.Models.CattleApi.Responses;

using System.Text.Json;
using Defra.Livestock.Be4Fe.Api.Models.CattleApi.Responses;

public sealed class CattleApiUserDetailsTest
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    [Fact]
    public void DeserializeShouldReadUserAndHoldings()
    {
        // Arrange
        const string json = """
                            {
                              "subject":"subject-123", "email":"alex@example.org", "firstName":"Alex",
                              "lastName":"Smith", "displayName":"Alex Smith",
                              "cphs":[
                                {"cph":"12/345/6789", "holdingId":"h1", "holdingName":"Home farm", "role":"KEEPER"},
                                {"cph":"11/222/3333", "holdingId":"h2", "holdingName":"Other farm", "role":"OWNER"}
                              ]
                            }
                            """;

        // Act
        var result = JsonSerializer.Deserialize<CattleApiUserDetails>(json, Options);

        // Assert
        result.ShouldNotBeNull();
        result.Subject.ShouldBe("subject-123");
        result.Email.ShouldBe("alex@example.org");
        result.FirstName.ShouldBe("Alex");
        result.LastName.ShouldBe("Smith");
        result.DisplayName.ShouldBe("Alex Smith");
        result.Cphs.ShouldNotBeNull();
        result.Cphs.Count.ShouldBe(2);
        result.Cphs[0].Cph.ShouldBe("12/345/6789");
        result.Cphs[0].HoldingId.ShouldBe("h1");
        result.Cphs[1].HoldingName.ShouldBe("Other farm");
        result.Cphs[1].Role.ShouldBe("OWNER");
    }

    [Fact]
    public void DeserializeShouldAllowNullAndMissingUserFields()
    {
        // Act
        var result =
            JsonSerializer.Deserialize<CattleApiUserDetails>("""{"subject":"subject-123","cphs":null}""", Options);

        // Assert
        result.ShouldNotBeNull();
        result.Subject.ShouldBe("subject-123");
        result.Cphs.ShouldBeNull();
        result.Email.ShouldBeNull();
        result.FirstName.ShouldBeNull();
        result.LastName.ShouldBeNull();
        result.DisplayName.ShouldBeNull();
    }
}
