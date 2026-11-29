```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]    : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method             | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ExistsAsync_False  | 1.055 μs | 0.0045 μs | 0.0060 μs |  0.83 |    0.01 | 0.0362 |     616 B |        1.24 |
| ExistsAsync_True   | 1.111 μs | 0.0113 μs | 0.0162 μs |  0.87 |    0.02 | 0.0362 |     616 B |        1.24 |
| GetAsync_CacheHit  | 1.274 μs | 0.0116 μs | 0.0170 μs |  1.00 |    0.02 | 0.0286 |     496 B |        1.00 |
| GetAsync_CacheMiss | 1.039 μs | 0.0088 μs | 0.0123 μs |  0.82 |    0.01 | 0.0362 |     616 B |        1.24 |
