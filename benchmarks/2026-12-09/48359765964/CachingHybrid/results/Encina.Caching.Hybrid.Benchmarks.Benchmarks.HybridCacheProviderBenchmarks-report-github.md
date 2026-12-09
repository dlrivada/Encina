```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.15GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.08 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean     | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------- |---------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| ExistsAsync_False  | 760.5 ns | 215.9 ns | 11.83 ns |  0.80 |    0.01 | 0.0372 |     624 B |        1.24 |
| ExistsAsync_True   | 824.0 ns | 591.6 ns | 32.43 ns |  0.87 |    0.03 | 0.0372 |     624 B |        1.24 |
| GetAsync_CacheHit  | 949.7 ns | 105.8 ns |  5.80 ns |  1.00 |    0.00 | 0.0286 |     504 B |        1.00 |
| GetAsync_CacheMiss | 774.6 ns | 109.1 ns |  5.98 ns |  0.82 |    0.01 | 0.0372 |     624 B |        1.24 |
