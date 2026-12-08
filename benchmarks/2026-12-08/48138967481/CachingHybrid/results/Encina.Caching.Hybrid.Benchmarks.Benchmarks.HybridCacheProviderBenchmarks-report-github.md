```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.04 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method             | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ExistsAsync_False  | 1.426 μs | 0.0863 μs | 0.0047 μs |  0.84 | 0.0248 |     624 B |        1.24 |
| ExistsAsync_True   | 1.524 μs | 0.1096 μs | 0.0060 μs |  0.90 | 0.0248 |     624 B |        1.24 |
| GetAsync_CacheHit  | 1.692 μs | 0.0429 μs | 0.0024 μs |  1.00 | 0.0191 |     504 B |        1.00 |
| GetAsync_CacheMiss | 1.336 μs | 0.0204 μs | 0.0011 μs |  0.79 | 0.0248 |     624 B |        1.24 |
