// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Security.Claims;
using FluentAssertions;
using FluentAssertions.Equivalency;
using IdentityServer4.EntityFramework.Mappers;
using IdentityServer4.Models;
using Xunit;

namespace IdentityServer4.EntityFramework.UnitTests.Mappers
{
    /// <summary>
    /// Characterization tests for the entity/model mappers. Written against the AutoMapper
    /// implementation before it was replaced (SDS-1595), so the hand-written mappers must
    /// behave the same way. The "full" fixtures set every public property to a non-default
    /// value, and a guard test fails if a new property is added to a model without being
    /// set here, so a property the mapper forgets shows up as a test failure.
    /// </summary>
    public class MapperRoundTripTests
    {
        private static readonly DateTime SecretExpiration = new DateTime(2030, 1, 2, 3, 4, 5, DateTimeKind.Utc);

        // Entity members that exist only in the database and are not on the models.
        private static readonly string[] EntityOnlyMembers =
        {
            "Id", "Created", "Updated", "LastAccessed", "NonEditable",
            "ClientId", "Client", "ApiResourceId", "ApiResource",
            "IdentityResourceId", "IdentityResource", "ScopeId", "Scope"
        };

        private static Client FullClient() => new Client
        {
            Enabled = false,
            ClientId = "client",
            ProtocolType = "wsfed",
            ClientSecrets =
            {
                new Secret("secret1", "description1", SecretExpiration) { Type = "X509Thumbprint" },
                new Secret("secret2")
            },
            RequireClientSecret = false,
            ClientName = "name",
            Description = "description",
            ClientUri = "https://client",
            LogoUri = "https://client/logo",
            RequireConsent = true,
            AllowRememberConsent = false,
            AllowedGrantTypes = { GrantType.ClientCredentials, GrantType.ResourceOwnerPassword },
            RequirePkce = false,
            AllowPlainTextPkce = true,
            RequireRequestObject = true,
            AllowAccessTokensViaBrowser = true,
            RedirectUris = { "https://client/r1", "https://client/r2" },
            PostLogoutRedirectUris = { "https://client/p1" },
            FrontChannelLogoutUri = "https://client/front",
            FrontChannelLogoutSessionRequired = false,
            BackChannelLogoutUri = "https://client/back",
            BackChannelLogoutSessionRequired = false,
            AllowOfflineAccess = true,
            AllowedScopes = { "openid", "api1" },
            AlwaysIncludeUserClaimsInIdToken = true,
            IdentityTokenLifetime = 1,
            AllowedIdentityTokenSigningAlgorithms = { "RS256", "ES256" },
            AccessTokenLifetime = 2,
            AuthorizationCodeLifetime = 3,
            AbsoluteRefreshTokenLifetime = 4,
            SlidingRefreshTokenLifetime = 5,
            ConsentLifetime = 6,
            RefreshTokenUsage = TokenUsage.ReUse,
            UpdateAccessTokenClaimsOnRefresh = true,
            RefreshTokenExpiration = TokenExpiration.Sliding,
            AccessTokenType = AccessTokenType.Reference,
            EnableLocalLogin = false,
            IdentityProviderRestrictions = { "Google" },
            IncludeJwtId = false,
            Claims = { new ClientClaim("type1", "value1"), new ClientClaim("type2", "value2") },
            AlwaysSendClientClaims = true,
            ClientClaimsPrefix = "prefix_",
            PairWiseSubjectSalt = "salt",
            UserSsoLifetime = 7,
            UserCodeType = "usercode",
            DeviceCodeLifetime = 8,
            AllowedCorsOrigins = { "https://origin" },
            Properties = { { "k1", "v1" }, { "k2", "v2" } }
        };

        private static ApiResource FullApiResource() => new ApiResource
        {
            Enabled = false,
            Name = "api",
            DisplayName = "API",
            Description = "description",
            ShowInDiscoveryDocument = false,
            UserClaims = { "claim1", "claim2" },
            Properties = { { "k1", "v1" } },
            ApiSecrets = { new Secret("secret1", "description1", SecretExpiration) { Type = "X509Thumbprint" } },
            Scopes = { "scope1", "scope2" },
            AllowedAccessTokenSigningAlgorithms = { "RS256", "PS256" }
        };

        private static ApiScope FullApiScope() => new ApiScope
        {
            Enabled = false,
            Name = "scope",
            DisplayName = "Scope",
            Description = "description",
            ShowInDiscoveryDocument = false,
            UserClaims = { "claim1", "claim2" },
            Properties = { { "k1", "v1" } },
            Required = true,
            Emphasize = true
        };

        private static IdentityResource FullIdentityResource() => new IdentityResource
        {
            Enabled = false,
            Name = "profile",
            DisplayName = "Profile",
            Description = "description",
            ShowInDiscoveryDocument = false,
            UserClaims = { "claim1", "claim2" },
            Properties = { { "k1", "v1" } },
            Required = true,
            Emphasize = true
        };

        private static PersistedGrant FullPersistedGrant() => new PersistedGrant
        {
            Key = "key",
            Type = "type",
            SubjectId = "sub",
            SessionId = "sid",
            ClientId = "client",
            Description = "description",
            CreationTime = new DateTime(2020, 1, 2, 3, 4, 5, DateTimeKind.Utc),
            Expiration = new DateTime(2021, 1, 2, 3, 4, 5, DateTimeKind.Utc),
            ConsumedTime = new DateTime(2020, 6, 2, 3, 4, 5, DateTimeKind.Utc),
            Data = "data"
        };

        public static IEnumerable<object[]> FullModels()
        {
            yield return new object[] { FullClient(), new Client() };
            yield return new object[] { FullApiResource(), new ApiResource() };
            yield return new object[] { FullApiScope(), new ApiScope() };
            yield return new object[] { FullIdentityResource(), new IdentityResource() };
            yield return new object[] { FullPersistedGrant(), new PersistedGrant() };
        }

        // Guard: every public settable property of each "full" fixture differs from the
        // model's default, so the round-trip tests below cover every property.
        [Theory]
        [MemberData(nameof(FullModels))]
        public void full_fixtures_set_every_property(object full, object defaults)
        {
            var props = full.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanRead && p.CanWrite);

            foreach (var p in props)
            {
                var actual = p.GetValue(full);
                var original = p.GetValue(defaults);

                if (actual is System.Collections.IEnumerable list && !(actual is string))
                {
                    list.Cast<object>().Should().NotBeEmpty($"{full.GetType().Name}.{p.Name} must be filled in the fixture");
                }
                else
                {
                    actual.Should().NotBe(original, $"{full.GetType().Name}.{p.Name} must differ from the default in the fixture");
                }
            }
        }

        [Fact]
        public void client_round_trip_keeps_every_property()
        {
            var model = FullClient();
            model.ToEntity().ToModel().Should().BeEquivalentTo(model);
        }

        [Fact]
        public void api_resource_round_trip_keeps_every_property()
        {
            var model = FullApiResource();
            model.ToEntity().ToModel().Should().BeEquivalentTo(model);
        }

        [Fact]
        public void api_scope_round_trip_keeps_every_property()
        {
            var model = FullApiScope();
            model.ToEntity().ToModel().Should().BeEquivalentTo(model);
        }

        [Fact]
        public void identity_resource_round_trip_keeps_every_property()
        {
            var model = FullIdentityResource();
            model.ToEntity().ToModel().Should().BeEquivalentTo(model);
        }

        [Fact]
        public void persisted_grant_update_entity_copies_every_property()
        {
            var model = FullPersistedGrant();
            var entity = new Entities.PersistedGrant
            {
                Key = "old", Type = "old", SubjectId = "old", SessionId = "old", ClientId = "old",
                Description = "old", CreationTime = DateTime.MinValue, Expiration = null, ConsumedTime = null, Data = "old"
            };

            model.UpdateEntity(entity);

            entity.Should().BeEquivalentTo(model);
        }

        [Fact]
        public void persisted_grant_round_trip_keeps_every_property()
        {
            var model = FullPersistedGrant();
            model.ToEntity().ToModel().Should().BeEquivalentTo(model);
        }

        // Entity -> model -> entity: every database column that has a model counterpart survives.
        [Fact]
        public void client_entity_round_trip_keeps_every_mapped_column()
        {
            var entity = FullClient().ToEntity();
            entity.ToModel().ToEntity().Should().BeEquivalentTo(entity, o => o.Excluding((IMemberInfo m) => EntityOnlyMembers.Contains(m.Name)));
        }

        [Fact]
        public void api_resource_entity_round_trip_keeps_every_mapped_column()
        {
            var entity = FullApiResource().ToEntity();
            entity.ToModel().ToEntity().Should().BeEquivalentTo(entity, o => o.Excluding((IMemberInfo m) => EntityOnlyMembers.Contains(m.Name)));
        }

        [Fact]
        public void api_scope_entity_round_trip_keeps_every_mapped_column()
        {
            var entity = FullApiScope().ToEntity();
            entity.ToModel().ToEntity().Should().BeEquivalentTo(entity, o => o.Excluding((IMemberInfo m) => EntityOnlyMembers.Contains(m.Name)));
        }

        [Fact]
        public void identity_resource_entity_round_trip_keeps_every_mapped_column()
        {
            var entity = FullIdentityResource().ToEntity();
            entity.ToModel().ToEntity().Should().BeEquivalentTo(entity, o => o.Excluding((IMemberInfo m) => EntityOnlyMembers.Contains(m.Name)));
        }

        [Fact]
        public void client_to_entity_writes_columns()
        {
            var entity = FullClient().ToEntity();

            entity.ClientId.Should().Be("client");
            entity.ProtocolType.Should().Be("wsfed");
            entity.RefreshTokenUsage.Should().Be((int)TokenUsage.ReUse);
            entity.RefreshTokenExpiration.Should().Be((int)TokenExpiration.Sliding);
            entity.AccessTokenType.Should().Be((int)AccessTokenType.Reference);
            entity.AllowedIdentityTokenSigningAlgorithms.Should().Be("RS256,ES256");
            entity.AllowedGrantTypes.Select(x => x.GrantType).Should().BeEquivalentTo(GrantType.ClientCredentials, GrantType.ResourceOwnerPassword);
            entity.RedirectUris.Select(x => x.RedirectUri).Should().BeEquivalentTo("https://client/r1", "https://client/r2");
            entity.PostLogoutRedirectUris.Select(x => x.PostLogoutRedirectUri).Should().BeEquivalentTo("https://client/p1");
            entity.AllowedScopes.Select(x => x.Scope).Should().BeEquivalentTo("openid", "api1");
            entity.IdentityProviderRestrictions.Select(x => x.Provider).Should().BeEquivalentTo("Google");
            entity.AllowedCorsOrigins.Select(x => x.Origin).Should().BeEquivalentTo("https://origin");
            entity.Claims.Select(x => (x.Type, x.Value)).Should().BeEquivalentTo(new[] { ("type1", "value1"), ("type2", "value2") });
            entity.Properties.Select(x => (x.Key, x.Value)).Should().BeEquivalentTo(new[] { ("k1", "v1"), ("k2", "v2") });

            var secret = entity.ClientSecrets.Single(x => x.Value == "secret1");
            secret.Description.Should().Be("description1");
            secret.Expiration.Should().Be(SecretExpiration);
            secret.Type.Should().Be("X509Thumbprint");
        }

        [Fact]
        public void api_resource_to_entity_writes_columns()
        {
            var entity = FullApiResource().ToEntity();

            entity.Name.Should().Be("api");
            entity.AllowedAccessTokenSigningAlgorithms.Should().Be("RS256,PS256");
            entity.Secrets.Should().ContainSingle(x => x.Value == "secret1" && x.Type == "X509Thumbprint" && x.Description == "description1" && x.Expiration == SecretExpiration);
            entity.Scopes.Select(x => x.Scope).Should().BeEquivalentTo("scope1", "scope2");
            entity.UserClaims.Select(x => x.Type).Should().BeEquivalentTo("claim1", "claim2");
            entity.Properties.Select(x => (x.Key, x.Value)).Should().BeEquivalentTo(new[] { ("k1", "v1") });
        }

        [Fact]
        public void to_entity_leaves_database_only_fields_at_their_defaults()
        {
            var before = DateTime.UtcNow.AddSeconds(-1);

            var client = FullClient().ToEntity();
            client.Id.Should().Be(0);
            client.NonEditable.Should().BeFalse();
            client.Updated.Should().BeNull();
            client.LastAccessed.Should().BeNull();
            client.Created.Should().BeOnOrAfter(before);
            client.ClientSecrets.Should().OnlyContain(x => x.Id == 0 && x.ClientId == 0 && x.Client == null);

            var api = FullApiResource().ToEntity();
            api.Id.Should().Be(0);
            api.NonEditable.Should().BeFalse();
            api.Created.Should().BeOnOrAfter(before);

            var identity = FullIdentityResource().ToEntity();
            identity.Id.Should().Be(0);
            identity.NonEditable.Should().BeFalse();
        }

        [Fact]
        public void default_models_map_to_entities_with_empty_lists()
        {
            var client = new Client().ToEntity();
            client.ClientSecrets.Should().NotBeNull().And.BeEmpty();
            client.AllowedGrantTypes.Should().NotBeNull().And.BeEmpty();
            client.RedirectUris.Should().NotBeNull().And.BeEmpty();
            client.PostLogoutRedirectUris.Should().NotBeNull().And.BeEmpty();
            client.AllowedScopes.Should().NotBeNull().And.BeEmpty();
            client.IdentityProviderRestrictions.Should().NotBeNull().And.BeEmpty();
            client.Claims.Should().NotBeNull().And.BeEmpty();
            client.AllowedCorsOrigins.Should().NotBeNull().And.BeEmpty();
            client.Properties.Should().NotBeNull().And.BeEmpty();
            client.AllowedIdentityTokenSigningAlgorithms.Should().BeNull();

            var api = new ApiResource().ToEntity();
            api.Secrets.Should().NotBeNull().And.BeEmpty();
            api.Scopes.Should().NotBeNull().And.BeEmpty();
            api.UserClaims.Should().NotBeNull().And.BeEmpty();
            api.Properties.Should().NotBeNull().And.BeEmpty();
            api.AllowedAccessTokenSigningAlgorithms.Should().BeNull();

            var scope = new ApiScope().ToEntity();
            scope.UserClaims.Should().NotBeNull().And.BeEmpty();
            scope.Properties.Should().NotBeNull().And.BeEmpty();

            var identity = new IdentityResource().ToEntity();
            identity.UserClaims.Should().NotBeNull().And.BeEmpty();
            identity.Properties.Should().NotBeNull().And.BeEmpty();
        }

        [Fact]
        public void entities_with_null_lists_map_to_models_with_empty_collections()
        {
            var client = new Entities.Client().ToModel();
            client.ClientSecrets.Should().NotBeNull().And.BeEmpty();
            client.AllowedGrantTypes.Should().NotBeNull().And.BeEmpty();
            client.RedirectUris.Should().NotBeNull().And.BeEmpty();
            client.PostLogoutRedirectUris.Should().NotBeNull().And.BeEmpty();
            client.AllowedScopes.Should().NotBeNull().And.BeEmpty();
            client.IdentityProviderRestrictions.Should().NotBeNull().And.BeEmpty();
            client.Claims.Should().NotBeNull().And.BeEmpty();
            client.AllowedCorsOrigins.Should().NotBeNull().And.BeEmpty();
            client.Properties.Should().NotBeNull().And.BeEmpty();
            client.AllowedIdentityTokenSigningAlgorithms.Should().NotBeNull().And.BeEmpty();

            var api = new Entities.ApiResource().ToModel();
            api.ApiSecrets.Should().NotBeNull().And.BeEmpty();
            api.Scopes.Should().NotBeNull().And.BeEmpty();
            api.UserClaims.Should().NotBeNull().And.BeEmpty();
            api.Properties.Should().NotBeNull().And.BeEmpty();
            api.AllowedAccessTokenSigningAlgorithms.Should().NotBeNull().And.BeEmpty();

            var scope = new Entities.ApiScope().ToModel();
            scope.UserClaims.Should().NotBeNull().And.BeEmpty();
            scope.Properties.Should().NotBeNull().And.BeEmpty();

            var identity = new Entities.IdentityResource().ToModel();
            identity.UserClaims.Should().NotBeNull().And.BeEmpty();
            identity.Properties.Should().NotBeNull().And.BeEmpty();
        }

        [Fact]
        public void null_maps_to_null()
        {
            ((Client)null).ToEntity().Should().BeNull();
            ((Entities.Client)null).ToModel().Should().BeNull();
            ((ApiResource)null).ToEntity().Should().BeNull();
            ((Entities.ApiResource)null).ToModel().Should().BeNull();
            ((ApiScope)null).ToEntity().Should().BeNull();
            ((Entities.ApiScope)null).ToModel().Should().BeNull();
            ((IdentityResource)null).ToEntity().Should().BeNull();
            ((Entities.IdentityResource)null).ToModel().Should().BeNull();
            ((PersistedGrant)null).ToEntity().Should().BeNull();
            ((Entities.PersistedGrant)null).ToModel().Should().BeNull();
        }

        [Fact]
        public void signing_algorithms_are_split_on_commas_without_empty_or_duplicate_entries()
        {
            new Entities.Client { AllowedIdentityTokenSigningAlgorithms = "  RS256,ES256,,RS256  " }.ToModel()
                .AllowedIdentityTokenSigningAlgorithms.Should().BeEquivalentTo("RS256", "ES256");

            new Entities.ApiResource { AllowedAccessTokenSigningAlgorithms = "PS256,,PS256" }.ToModel()
                .AllowedAccessTokenSigningAlgorithms.Should().BeEquivalentTo("PS256");

            new Entities.Client { AllowedIdentityTokenSigningAlgorithms = "   " }.ToModel()
                .AllowedIdentityTokenSigningAlgorithms.Should().BeEmpty();
        }

        [Fact]
        public void signing_algorithm_items_are_not_trimmed_individually()
        {
            // Only the whole string is trimmed, so a space after a comma stays on the item.
            new Entities.Client { AllowedIdentityTokenSigningAlgorithms = "RS256, ES256" }.ToModel()
                .AllowedIdentityTokenSigningAlgorithms.Should().BeEquivalentTo("RS256", " ES256");
        }

        [Fact]
        public void client_claims_always_load_as_string_claims()
        {
            var model = new Client { Claims = { new ClientClaim("type", "42", ClaimValueTypes.Integer) } };

            var entity = model.ToEntity();
            entity.Claims.Single().Type.Should().Be("type");
            entity.Claims.Single().Value.Should().Be("42");

            entity.ToModel().Claims.Single().ValueType.Should().Be(ClaimValueTypes.String);
        }

        [Fact]
        public void null_protocol_type_and_secret_type_are_copied_as_null()
        {
            var model = new Entities.Client
            {
                ProtocolType = null,
                ClientSecrets = new List<Entities.ClientSecret> { new Entities.ClientSecret { Value = "s", Type = null } }
            }.ToModel();

            model.ProtocolType.Should().BeNull();
            model.ClientSecrets.Single().Type.Should().BeNull();
        }

        [Fact]
        public void duplicate_redirect_uri_rows_are_kept()
        {
            var model = new Entities.Client
            {
                RedirectUris = new List<Entities.ClientRedirectUri>
                {
                    new Entities.ClientRedirectUri { RedirectUri = "https://r" },
                    new Entities.ClientRedirectUri { RedirectUri = "https://r" }
                }
            }.ToModel();

            // AutoMapper filled model collections with new lists, not sets, so duplicates stay.
            model.RedirectUris.Should().HaveCount(2);
        }

        [Fact]
        public void model_collections_are_lists_after_loading()
        {
            var client = FullClient().ToEntity().ToModel();
            client.ClientSecrets.Should().BeOfType<List<Secret>>();
            client.RedirectUris.Should().BeOfType<List<string>>();
            client.PostLogoutRedirectUris.Should().BeOfType<List<string>>();
            client.AllowedScopes.Should().BeOfType<List<string>>();
            client.IdentityProviderRestrictions.Should().BeOfType<List<string>>();
            client.AllowedCorsOrigins.Should().BeOfType<List<string>>();
            client.Claims.Should().BeOfType<List<ClientClaim>>();
            client.Properties.Should().BeOfType<Dictionary<string, string>>();
            client.AllowedIdentityTokenSigningAlgorithms.Should().BeOfType<List<string>>();

            var api = FullApiResource().ToEntity().ToModel();
            api.ApiSecrets.Should().BeOfType<List<Secret>>();
            api.Scopes.Should().BeOfType<List<string>>();
            api.UserClaims.Should().BeOfType<List<string>>();
            api.Properties.Should().BeOfType<Dictionary<string, string>>();
            api.AllowedAccessTokenSigningAlgorithms.Should().BeOfType<List<string>>();

            var scope = FullApiScope().ToEntity().ToModel();
            scope.UserClaims.Should().BeOfType<List<string>>();
            scope.Properties.Should().BeOfType<Dictionary<string, string>>();

            var identity = FullIdentityResource().ToEntity().ToModel();
            identity.UserClaims.Should().BeOfType<List<string>>();
            identity.Properties.Should().BeOfType<Dictionary<string, string>>();

            var entity = FullClient().ToEntity();
            entity.ClientSecrets.Should().BeOfType<List<Entities.ClientSecret>>();
            entity.RedirectUris.Should().BeOfType<List<Entities.ClientRedirectUri>>();
        }

        [Fact]
        public void duplicate_grant_type_rows_throw()
        {
            var entity = new Entities.Client
            {
                AllowedGrantTypes = new List<Entities.ClientGrantType>
                {
                    new Entities.ClientGrantType { GrantType = GrantType.ClientCredentials },
                    new Entities.ClientGrantType { GrantType = GrantType.ClientCredentials }
                }
            };

            Action act = () => entity.ToModel();
            act.Should().Throw<Exception>().Where(e => (e.InnerException ?? e).Message.Contains("duplicate"));
        }

        [Fact]
        public void conflicting_grant_types_in_database_throw()
        {
            var entity = new Entities.Client
            {
                AllowedGrantTypes = new List<Entities.ClientGrantType>
                {
                    new Entities.ClientGrantType { GrantType = GrantType.Implicit },
                    new Entities.ClientGrantType { GrantType = GrantType.AuthorizationCode }
                }
            };

            Action act = () => entity.ToModel();
            act.Should().Throw<Exception>();
        }

        [Fact]
        public void duplicate_property_keys_throw_for_resources_and_scopes()
        {
            Action api = () => new Entities.ApiResource
            {
                Properties = new List<Entities.ApiResourceProperty>
                {
                    new Entities.ApiResourceProperty { Key = "k", Value = "1" },
                    new Entities.ApiResourceProperty { Key = "k", Value = "2" }
                }
            }.ToModel();
            api.Should().Throw<Exception>();

            Action scope = () => new Entities.ApiScope
            {
                Properties = new List<Entities.ApiScopeProperty>
                {
                    new Entities.ApiScopeProperty { Key = "k", Value = "1" },
                    new Entities.ApiScopeProperty { Key = "k", Value = "2" }
                }
            }.ToModel();
            scope.Should().Throw<Exception>();

            Action identity = () => new Entities.IdentityResource
            {
                Properties = new List<Entities.IdentityResourceProperty>
                {
                    new Entities.IdentityResourceProperty { Key = "k", Value = "1" },
                    new Entities.IdentityResourceProperty { Key = "k", Value = "2" }
                }
            }.ToModel();
            identity.Should().Throw<Exception>();
        }
    }
}
