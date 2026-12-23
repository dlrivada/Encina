```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.40GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.13 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean     | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------- |---------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| ExistsAsync_False  | 783.8 ns | 388.25 ns | 21.28 ns |  0.86 |    0.02 | 0.0372 |     624 B |        1.24 |
| ExistsAsync_True   | 854.7 ns | 467.02 ns | 25.60 ns |  0.93 |    0.02 | 0.0372 |     624 B |        1.24 |
| GetAsync_CacheHit  | 914.5 ns |  71.63 ns |  3.93 ns |  1.00 |    0.00 | 0.0296 |     504 B |        1.00 |
| GetAsync_CacheMiss | 751.4 ns |  97.55 ns |  5.35 ns |  0.82 |    0.01 | 0.0372 |     624 B |        1.24 |
