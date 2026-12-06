```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.65GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.99 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method             | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  | 1.064 μs | 0.0058 μs | 0.0079 μs |  0.86 | 0.0362 |     624 B |        1.24 |
| ExistsAsync_True   | 1.134 μs | 0.0032 μs | 0.0046 μs |  0.92 | 0.0362 |     624 B |        1.24 |
| GetAsync_CacheHit  | 1.230 μs | 0.0039 μs | 0.0055 μs |  1.00 | 0.0286 |     504 B |        1.00 |
| GetAsync_CacheMiss | 1.072 μs | 0.0029 μs | 0.0041 μs |  0.87 | 0.0362 |     624 B |        1.24 |
