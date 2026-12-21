```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.09GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.11 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  | 1.172 μs | 0.0881 μs | 0.0048 μs |  0.80 | 0.0057 |     624 B |        1.24 |
| ExistsAsync_True   | 1.242 μs | 0.0643 μs | 0.0035 μs |  0.85 | 0.0057 |     624 B |        1.24 |
| GetAsync_CacheHit  | 1.458 μs | 0.1905 μs | 0.0104 μs |  1.00 | 0.0057 |     504 B |        1.00 |
| GetAsync_CacheMiss | 1.167 μs | 0.1230 μs | 0.0067 μs |  0.80 | 0.0057 |     624 B |        1.24 |
