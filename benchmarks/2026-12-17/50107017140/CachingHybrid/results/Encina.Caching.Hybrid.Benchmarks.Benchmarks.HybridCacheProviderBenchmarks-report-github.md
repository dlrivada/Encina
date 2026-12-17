```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.21GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.89 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean     | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |---------:|----------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  | 795.0 ns | 120.11 ns |  6.58 ns |  0.83 | 0.0372 |     624 B |        1.24 |
| ExistsAsync_True   | 887.2 ns | 177.46 ns |  9.73 ns |  0.92 | 0.0372 |     624 B |        1.24 |
| GetAsync_CacheHit  | 960.5 ns | 217.19 ns | 11.90 ns |  1.00 | 0.0286 |     504 B |        1.00 |
| GetAsync_CacheMiss | 764.9 ns |  36.07 ns |  1.98 ns |  0.80 | 0.0372 |     624 B |        1.24 |
