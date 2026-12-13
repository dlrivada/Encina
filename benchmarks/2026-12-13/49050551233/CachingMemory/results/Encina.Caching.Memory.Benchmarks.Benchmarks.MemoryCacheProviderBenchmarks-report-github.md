```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.59GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.65 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method             | Mean      | Error    | StdDev   | Median    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------- |----------:|---------:|---------:|----------:|------:|--------:|-------:|----------:|------------:|
| ExistsAsync_False  |  44.75 ns | 0.365 ns | 0.512 ns |  45.08 ns |  0.33 |    0.01 |      - |         - |        0.00 |
| ExistsAsync_True   |  51.12 ns | 0.139 ns | 0.190 ns |  51.10 ns |  0.37 |    0.01 |      - |         - |        0.00 |
| GetAsync_CacheHit  | 137.64 ns | 1.687 ns | 2.473 ns | 136.38 ns |  1.00 |    0.00 | 0.0086 |     144 B |        1.00 |
| GetAsync_CacheMiss | 104.00 ns | 3.463 ns | 4.741 ns |  99.85 ns |  0.76 |    0.04 |      - |         - |        0.00 |
