```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.73 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  | 1.208 μs | 0.1096 μs | 0.0060 μs |  0.82 | 0.0057 |     624 B |        1.24 |
| ExistsAsync_True   | 1.251 μs | 0.0752 μs | 0.0041 μs |  0.85 | 0.0057 |     624 B |        1.24 |
| GetAsync_CacheHit  | 1.478 μs | 0.3744 μs | 0.0205 μs |  1.00 | 0.0057 |     504 B |        1.00 |
| GetAsync_CacheMiss | 1.215 μs | 0.2325 μs | 0.0127 μs |  0.82 | 0.0057 |     624 B |        1.24 |
