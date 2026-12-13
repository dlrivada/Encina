```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.21GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.03 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                  | Mean       | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-----------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| GetOrSetAsync_CacheHit  |   845.9 ns |   5.13 ns |   7.19 ns |  1.00 |    0.00 | 0.0334 |      - |     560 B |        1.00 |
| GetOrSetAsync_CacheMiss | 4,423.1 ns | 167.61 ns | 240.39 ns |  5.23 |    0.28 | 0.1068 | 0.1030 |    1792 B |        3.20 |
| GetOrSetAsync_WithTags  | 8,340.5 ns | 535.62 ns | 750.86 ns |  9.86 |    0.88 | 0.1297 | 0.1221 |    2208 B |        3.94 |
