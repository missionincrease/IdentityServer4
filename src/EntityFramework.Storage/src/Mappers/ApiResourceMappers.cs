// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.


using System.Linq;
using IdentityServer4.EntityFramework.Entities;
using static IdentityServer4.EntityFramework.Mappers.MapperHelpers;

namespace IdentityServer4.EntityFramework.Mappers
{
    /// <summary>
    /// Extension methods to map to/from entity/model for API resources.
    /// </summary>
    public static class ApiResourceMappers
    {
        /// <summary>
        /// Maps an entity to a model.
        /// </summary>
        /// <param name="entity">The entity.</param>
        /// <returns></returns>
        public static Models.ApiResource ToModel(this ApiResource entity)
        {
            if (entity == null) return null;

            return new Models.ApiResource
            {
                Enabled = entity.Enabled,
                Name = entity.Name,
                DisplayName = entity.DisplayName,
                Description = entity.Description,
                ShowInDiscoveryDocument = entity.ShowInDiscoveryDocument,
                UserClaims = MapList(entity.UserClaims, x => x.Type),
                Properties = MapProperties(entity.Properties),
                ApiSecrets = MapList(entity.Secrets, MapSecret),
                Scopes = MapList(entity.Scopes, x => x.Scope),
                AllowedAccessTokenSigningAlgorithms = AllowedSigningAlgorithmsConverter.Convert(entity.AllowedAccessTokenSigningAlgorithms).ToList()
            };
        }

        /// <summary>
        /// Maps a model to an entity.
        /// </summary>
        /// <param name="model">The model.</param>
        /// <returns></returns>
        public static ApiResource ToEntity(this Models.ApiResource model)
        {
            if (model == null) return null;

            // Database-only columns (Id, Created, Updated, LastAccessed, NonEditable) keep the entity's defaults.
            return new ApiResource
            {
                Enabled = model.Enabled,
                Name = model.Name,
                DisplayName = model.DisplayName,
                Description = model.Description,
                AllowedAccessTokenSigningAlgorithms = AllowedSigningAlgorithmsConverter.Convert(model.AllowedAccessTokenSigningAlgorithms),
                ShowInDiscoveryDocument = model.ShowInDiscoveryDocument,
                Secrets = MapList(model.ApiSecrets, MapSecret<ApiResourceSecret>),
                Scopes = MapList(model.Scopes, x => new ApiResourceScope { Scope = x }),
                UserClaims = MapList(model.UserClaims, x => new ApiResourceClaim { Type = x }),
                Properties = MapProperties<ApiResourceProperty>(model.Properties)
            };
        }
    }
}
