// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.


using System;
using System.Collections.Generic;
using System.Linq;

namespace IdentityServer4.EntityFramework.Mappers
{
    /// <summary>
    /// Shared helpers for the hand-written mappers. They keep the behavior the
    /// AutoMapper-based mappers had: a null source collection becomes an empty one,
    /// and model collections are filled as new lists (duplicates are kept).
    /// </summary>
    internal static class MapperHelpers
    {
        public static List<TDestination> MapList<TSource, TDestination>(IEnumerable<TSource> source, Func<TSource, TDestination> map)
        {
            return source == null ? new List<TDestination>() : source.Select(map).ToList();
        }

        /// <summary>
        /// Builds a dictionary from property rows. A duplicate key throws, as before.
        /// </summary>
        public static Dictionary<string, string> MapProperties<TProperty>(IEnumerable<TProperty> source)
            where TProperty : Entities.Property
        {
            var result = new Dictionary<string, string>();
            if (source != null)
            {
                foreach (var item in source)
                {
                    result.Add(item.Key, item.Value);
                }
            }
            return result;
        }

        public static List<TProperty> MapProperties<TProperty>(IDictionary<string, string> source)
            where TProperty : Entities.Property, new()
        {
            return source == null
                ? new List<TProperty>()
                : source.Select(x => new TProperty { Key = x.Key, Value = x.Value }).ToList();
        }

        public static Models.Secret MapSecret(Entities.Secret entity)
        {
            return new Models.Secret
            {
                Description = entity.Description,
                Value = entity.Value,
                Expiration = entity.Expiration,
                Type = entity.Type
            };
        }

        public static TSecret MapSecret<TSecret>(Models.Secret model)
            where TSecret : Entities.Secret, new()
        {
            return new TSecret
            {
                Description = model.Description,
                Value = model.Value,
                Expiration = model.Expiration,
                Type = model.Type
            };
        }
    }
}
