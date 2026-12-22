```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.39GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.14 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-----------:|-----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| GetOrSetAsync_CacheHit  |   779.1 ns |   186.9 ns |  10.24 ns |  1.00 |    0.00 | 0.0334 |      - |     560 B |        1.00 |
| GetOrSetAsync_CacheMiss | 3,582.0 ns | 1,083.7 ns |  59.40 ns |  4.60 |    0.08 | 0.1068 | 0.1030 |    1792 B |        3.20 |
| GetOrSetAsync_WithTags  | 6,251.3 ns | 5,036.5 ns | 276.07 ns |  8.02 |    0.32 | 0.1297 | 0.1221 |    2208 B |        3.94 |
