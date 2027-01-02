```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.53GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.56 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean       | Error       | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-----------:|------------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| GetOrSetAsync_CacheHit  |   183.2 ns |     3.39 ns |   0.19 ns |  1.00 |    0.00 | 0.0031 |      - |     272 B |        1.00 |
| GetOrSetAsync_CacheMiss | 3,253.0 ns | 5,191.01 ns | 284.54 ns | 17.75 |    1.34 | 0.0114 | 0.0076 |    1056 B |        3.88 |
