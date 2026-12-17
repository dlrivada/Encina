```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.04GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.93 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean       | Error       | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-----------:|------------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| GetOrSetAsync_CacheHit  |   140.0 ns |    44.67 ns |   2.45 ns |  1.00 |    0.00 | 0.0162 |      - |     272 B |        1.00 |
| GetOrSetAsync_CacheMiss | 3,794.9 ns | 4,101.83 ns | 224.84 ns | 27.11 |    1.45 | 0.0610 | 0.0572 |    1056 B |        3.88 |
