```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.12GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.01 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean     | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------- |---------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| ExistsAsync_False  | 771.9 ns |  47.24 ns |  2.59 ns |  0.82 |    0.01 | 0.0372 |     624 B |        1.24 |
| ExistsAsync_True   | 845.7 ns | 345.23 ns | 18.92 ns |  0.90 |    0.02 | 0.0372 |     624 B |        1.24 |
| GetAsync_CacheHit  | 939.5 ns | 112.61 ns |  6.17 ns |  1.00 |    0.00 | 0.0296 |     504 B |        1.00 |
| GetAsync_CacheMiss | 782.4 ns | 230.93 ns | 12.66 ns |  0.83 |    0.01 | 0.0372 |     624 B |        1.24 |
