```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.28GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.07 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean     | Error     | StdDev   | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |---------:|----------:|---------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  | 739.3 ns | 107.66 ns |  5.90 ns |  0.82 | 0.0372 |     624 B |        1.24 |
| ExistsAsync_True   | 830.4 ns | 262.00 ns | 14.36 ns |  0.92 | 0.0372 |     624 B |        1.24 |
| GetAsync_CacheHit  | 899.0 ns |  64.69 ns |  3.55 ns |  1.00 | 0.0296 |     504 B |        1.00 |
| GetAsync_CacheMiss | 720.6 ns | 125.02 ns |  6.85 ns |  0.80 | 0.0372 |     624 B |        1.24 |
