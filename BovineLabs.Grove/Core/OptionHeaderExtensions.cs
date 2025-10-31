// <copyright file="OptionHeaderExtensions.cs" company="BovineLabs">
//     Copyright (c) BovineLabs. All rights reserved.
// </copyright>

namespace BovineLabs.Grove.Core
{
    using System;
    using Unity.Collections;
    using Unity.Entities;

    public static unsafe class OptionHeaderExtensions
    {
        public static int GetBest<T, TO, TC>(ref this BlobArray<BlobPtr<OptionHeader>> scorers, in EntityContext entityContext, ref T context, TC options)
            where T : unmanaged, IContext<T>
            where TO : unmanaged
            where TC : unmanaged, INativeList<TO>
        {
            var bestOption = -1;
            var bestScore = 0f;

            for (var index = 0; index < options.Length; index++)
            {
                var option = options[index];
                var score = 0.0f;

                for (var i = 0; i < scorers.Length; i++)
                {
                    score += Score(ref scorers[i].Value, entityContext, ref context, ref option);
                }

                if (score > bestScore)
                {
                    bestOption = index;
                    bestScore = score;
                }
            }

            return bestOption;
        }

        public static int GetBest<T, TO>(
            ref this BlobArray<BlobPtr<OptionHeader>> scorers, in EntityContext entityContext, ref T context, NativeArray<TO> options)
            where T : unmanaged, IContext<T>
            where TO : unmanaged
        {
            return GetBest(ref scorers, entityContext, ref context, options.AsReadOnlySpan());
        }

        public static int GetBest<T, TO>(
            ref this BlobArray<BlobPtr<OptionHeader>> scorers, in EntityContext entityContext, ref T context, TO* options, int length)
            where T : unmanaged, IContext<T>
            where TO : unmanaged
        {
            return GetBest(ref scorers, entityContext, ref context, new ReadOnlySpan<TO>(options, length));
        }

        public static int GetBest<T, TO>(
            ref this BlobArray<BlobPtr<OptionHeader>> scorers, in EntityContext entityContext, ref T context, ReadOnlySpan<TO> options)
            where T : unmanaged, IContext<T>
            where TO : unmanaged
        {
            var bestOption = -1;
            var bestScore = 0f;

            for (var index = 0; index < options.Length; index++)
            {
                var option = options[index];
                var score = 0.0f;

                for (var i = 0; i < scorers.Length; i++)
                {
                    score += Score(ref scorers[i].Value, entityContext, ref context, ref option);
                }

                if (score > bestScore)
                {
                    bestOption = index;
                    bestScore = score;
                }
            }

            return bestOption;
        }

        private static float Score<T, TO>(ref OptionHeader header, in EntityContext entityContext, ref T context, ref TO option)
            where T : unmanaged, IContext<T>
            where TO : unmanaged
        {
            return (OptionType)header.Type switch
            {
                OptionType.Default => 0,
                _ => context.OptionGenerated(ref header, in entityContext, ref context, ref option),
            };
        }
    }
}
