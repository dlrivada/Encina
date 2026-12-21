```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.21GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.15 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean     | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------- |---------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| ExistsAsync_False  | 763.8 ns |  47.83 ns |  2.62 ns |  0.83 |    0.02 | 0.0372 |     624 B |        1.24 |
| ExistsAsync_True   | 801.4 ns |  49.35 ns |  2.70 ns |  0.87 |    0.02 | 0.0372 |     624 B |        1.24 |
| GetAsync_CacheHit  | 922.1 ns | 458.06 ns | 25.11 ns |  1.00 |    0.00 | 0.0296 |     504 B |        1.00 |
| GetAsync_CacheMiss | 746.6 ns |  71.73 ns |  3.93 ns |  0.81 |    0.02 | 0.0372 |     624 B |        1.24 |
