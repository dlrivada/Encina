```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.16GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.22 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method             | Mean      | Error    | StdDev    | Median    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ExistsAsync_False  |  54.26 ns | 0.618 ns |  0.905 ns |  54.71 ns |  0.29 |    0.01 |      - |         - |        0.00 |
| ExistsAsync_True   |  69.63 ns | 2.345 ns |  3.288 ns |  72.31 ns |  0.37 |    0.02 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 187.18 ns | 0.998 ns |  1.494 ns | 187.08 ns |  1.00 |    0.00 | 0.0086 |     144 B |        1.00 |
| GetAsync_CacheMiss | 143.83 ns | 8.302 ns | 12.427 ns | 144.53 ns |  0.77 |    0.07 |      - |         - |        0.00 |
