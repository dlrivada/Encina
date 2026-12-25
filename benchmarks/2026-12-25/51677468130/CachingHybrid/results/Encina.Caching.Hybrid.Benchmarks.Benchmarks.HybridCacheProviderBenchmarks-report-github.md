```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.25GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.22 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method             | Mean     | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------- |---------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| ExistsAsync_False  | 795.4 ns |  9.68 ns | 14.49 ns |  0.81 |    0.03 | 0.0372 |     624 B |        1.24 |
| ExistsAsync_True   | 856.0 ns | 11.31 ns | 16.22 ns |  0.87 |    0.03 | 0.0372 |     624 B |        1.24 |
| GetAsync_CacheHit  | 980.1 ns | 23.69 ns | 34.72 ns |  1.00 |    0.00 | 0.0286 |     504 B |        1.00 |
| GetAsync_CacheMiss | 784.0 ns |  8.95 ns | 12.54 ns |  0.80 |    0.03 | 0.0372 |     624 B |        1.24 |
