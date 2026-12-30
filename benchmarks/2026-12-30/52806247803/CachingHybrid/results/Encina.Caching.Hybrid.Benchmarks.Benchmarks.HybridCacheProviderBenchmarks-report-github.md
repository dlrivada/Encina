```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.31GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.76 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean     | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------- |---------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| ExistsAsync_False  | 824.8 ns | 370.8 ns | 20.33 ns |  0.85 |    0.03 | 0.0372 |     624 B |        1.24 |
| ExistsAsync_True   | 888.4 ns | 107.3 ns |  5.88 ns |  0.91 |    0.02 | 0.0372 |     624 B |        1.24 |
| GetAsync_CacheHit  | 974.7 ns | 524.9 ns | 28.77 ns |  1.00 |    0.00 | 0.0296 |     504 B |        1.00 |
| GetAsync_CacheMiss | 849.7 ns | 157.6 ns |  8.64 ns |  0.87 |    0.02 | 0.0372 |     624 B |        1.24 |
