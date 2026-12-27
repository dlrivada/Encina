```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.89 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method             | Mean     | Error     | StdDev    | Median   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------- |---------:|----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| ExistsAsync_False  | 1.087 μs | 0.0045 μs | 0.0067 μs | 1.088 μs |  0.88 |    0.02 | 0.0362 |     624 B |        1.24 |
| ExistsAsync_True   | 1.090 μs | 0.0031 μs | 0.0043 μs | 1.090 μs |  0.88 |    0.02 | 0.0362 |     624 B |        1.24 |
| GetAsync_CacheHit  | 1.239 μs | 0.0211 μs | 0.0309 μs | 1.249 μs |  1.00 |    0.00 | 0.0286 |     504 B |        1.00 |
| GetAsync_CacheMiss | 1.039 μs | 0.0126 μs | 0.0172 μs | 1.028 μs |  0.84 |    0.02 | 0.0362 |     624 B |        1.24 |
