```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.40GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.81 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean     | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------- |---------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| ExistsAsync_False  | 751.5 ns | 147.8 ns |  8.10 ns |  0.77 |    0.01 | 0.0372 |     624 B |        1.24 |
| ExistsAsync_True   | 832.8 ns | 359.2 ns | 19.69 ns |  0.86 |    0.02 | 0.0372 |     624 B |        1.24 |
| GetAsync_CacheHit  | 970.9 ns | 103.6 ns |  5.68 ns |  1.00 |    0.00 | 0.0286 |     504 B |        1.00 |
| GetAsync_CacheMiss | 766.8 ns | 363.8 ns | 19.94 ns |  0.79 |    0.02 | 0.0372 |     624 B |        1.24 |
