```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.22GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.02 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean     | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------- |---------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| ExistsAsync_False  | 774.3 ns | 308.03 ns | 16.88 ns |  0.85 |    0.02 | 0.0372 |     624 B |        1.24 |
| ExistsAsync_True   | 875.6 ns | 382.75 ns | 20.98 ns |  0.96 |    0.02 | 0.0372 |     624 B |        1.24 |
| GetAsync_CacheHit  | 912.5 ns | 156.10 ns |  8.56 ns |  1.00 |    0.00 | 0.0296 |     504 B |        1.00 |
| GetAsync_CacheMiss | 724.9 ns |  97.76 ns |  5.36 ns |  0.79 |    0.01 | 0.0372 |     624 B |        1.24 |
