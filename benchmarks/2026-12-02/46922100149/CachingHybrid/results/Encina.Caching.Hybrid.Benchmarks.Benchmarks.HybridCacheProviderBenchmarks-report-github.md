```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.09GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.92 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  | 1.196 μs | 0.1915 μs | 0.0105 μs |  0.83 | 0.0057 |     624 B |        1.24 |
| ExistsAsync_True   | 1.223 μs | 0.2381 μs | 0.0131 μs |  0.85 | 0.0057 |     624 B |        1.24 |
| GetAsync_CacheHit  | 1.438 μs | 0.2056 μs | 0.0113 μs |  1.00 | 0.0057 |     504 B |        1.00 |
| GetAsync_CacheMiss | 1.185 μs | 0.3529 μs | 0.0193 μs |  0.82 | 0.0057 |     624 B |        1.24 |
