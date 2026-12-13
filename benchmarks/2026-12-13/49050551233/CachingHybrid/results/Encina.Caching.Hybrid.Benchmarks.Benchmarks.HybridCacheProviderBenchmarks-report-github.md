```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.44GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.71 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method             | Mean     | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------- |---------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| ExistsAsync_False  | 710.0 ns |  1.58 ns |  2.37 ns |  0.81 |    0.02 | 0.0372 |     624 B |        1.24 |
| ExistsAsync_True   | 794.5 ns |  6.52 ns |  9.76 ns |  0.91 |    0.02 | 0.0372 |     624 B |        1.24 |
| GetAsync_CacheHit  | 877.1 ns | 12.58 ns | 17.64 ns |  1.00 |    0.00 | 0.0296 |     504 B |        1.00 |
| GetAsync_CacheMiss | 699.5 ns |  7.27 ns | 10.43 ns |  0.80 |    0.02 | 0.0372 |     624 B |        1.24 |
