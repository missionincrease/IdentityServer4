// Copyright (c) Brock Allen & Dominick Baier. All rights reserved.
// Licensed under the Apache License, Version 2.0. See LICENSE in the project root for license information.


using System;
using System.Collections.Generic;
using System.Linq;

namespace IdentityServer4.EntityFramework.Mappers
{
    /// <summary>
    /// Converts the comma-separated signing algorithm column to and from a collection.
    /// </summary>
    internal static class AllowedSigningAlgorithmsConverter
    {
        /// <summary>
        /// Joins the algorithms with commas. Returns null for a null or empty collection.
        /// </summary>
        public static string Convert(ICollection<string> sourceMember)
        {
            if (sourceMember == null || !sourceMember.Any())
            {
                return null;
            }
            return sourceMember.Aggregate((x, y) => $"{x},{y}");
        }

        /// <summary>
        /// Trims the whole string, splits it on commas, and drops empty and duplicate entries.
        /// Individual entries are not trimmed.
        /// </summary>
        public static ICollection<string> Convert(string sourceMember)
        {
            var list = new HashSet<string>();
            if (!String.IsNullOrWhiteSpace(sourceMember))
            {
                sourceMember = sourceMember.Trim();
                foreach (var item in sourceMember.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Distinct())
                {
                    list.Add(item);
                }
            }
            return list;
        }
    }
}
