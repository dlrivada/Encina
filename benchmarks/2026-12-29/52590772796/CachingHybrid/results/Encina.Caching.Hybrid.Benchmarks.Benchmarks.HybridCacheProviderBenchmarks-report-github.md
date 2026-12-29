```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.65GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.82 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  | 1.266 μs | 0.1755 μs | 0.0096 μs |  0.79 | 0.0362 |     624 B |        1.24 |
| ExistsAsync_True   | 1.346 μs | 0.2873 μs | 0.0157 μs |  0.84 | 0.0362 |     624 B |        1.24 |
| GetAsync_CacheHit  | 1.597 μs | 0.0183 μs | 0.0010 μs |  1.00 | 0.0286 |     504 B |        1.00 |
| GetAsync_CacheMiss | 1.263 μs | 0.2039 μs | 0.0112 μs |  0.79 | 0.0362 |     624 B |        1.24 |
