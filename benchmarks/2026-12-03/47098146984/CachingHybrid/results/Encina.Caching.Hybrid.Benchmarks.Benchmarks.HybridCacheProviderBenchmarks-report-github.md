```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.46GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean     | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------- |---------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| ExistsAsync_False  | 732.7 ns | 115.56 ns |  6.33 ns |  0.78 |    0.01 | 0.0372 |     624 B |        1.24 |
| ExistsAsync_True   | 823.5 ns | 674.50 ns | 36.97 ns |  0.88 |    0.03 | 0.0372 |     624 B |        1.24 |
| GetAsync_CacheHit  | 936.7 ns |  23.77 ns |  1.30 ns |  1.00 |    0.00 | 0.0296 |     504 B |        1.00 |
| GetAsync_CacheMiss | 757.4 ns | 163.69 ns |  8.97 ns |  0.81 |    0.01 | 0.0372 |     624 B |        1.24 |
