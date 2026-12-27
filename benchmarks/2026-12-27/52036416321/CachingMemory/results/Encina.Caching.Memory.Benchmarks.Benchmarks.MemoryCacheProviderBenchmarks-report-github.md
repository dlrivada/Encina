```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.14GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.25 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method             | Mean      | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| ExistsAsync_False  |  37.16 ns | 0.569 ns | 0.834 ns |  0.33 |    0.01 |      - |         - |        0.00 |
| ExistsAsync_True   |  41.58 ns | 0.293 ns | 0.411 ns |  0.37 |    0.01 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 111.42 ns | 1.491 ns | 2.138 ns |  1.00 |    0.00 | 0.0086 |     144 B |        1.00 |
| GetAsync_CacheMiss |  79.05 ns | 1.416 ns | 2.031 ns |  0.71 |    0.02 |      - |         - |        0.00 |
