```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.77 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean       | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------- |-----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| ExistsAsync_False  |   843.8 ns | 342.96 ns | 18.80 ns |  0.81 |    0.02 | 0.0372 |     624 B |        1.24 |
| ExistsAsync_True   |   908.8 ns | 359.68 ns | 19.72 ns |  0.87 |    0.02 | 0.0372 |     624 B |        1.24 |
| GetAsync_CacheHit  | 1,046.8 ns |  29.19 ns |  1.60 ns |  1.00 |    0.00 | 0.0286 |     504 B |        1.00 |
| GetAsync_CacheMiss |   837.2 ns | 168.51 ns |  9.24 ns |  0.80 |    0.01 | 0.0372 |     624 B |        1.24 |
