using System;
using System.Collections.Generic;
using System.Linq;

namespace StudentInformationSys.Services
{
    public class RandomizationService
    {
        private readonly Random _random = new();

        public List<T> Shuffle<T>(IEnumerable<T> source)
        {
            var list = source.ToList();
            int n = list.Count;
            while (n > 1)
            {
                n--;
                int k = _random.Next(n + 1);
                T value = list[k];
                list[k] = list[n];
                list[n] = value;
            }
            return list;
        }
    }
}
