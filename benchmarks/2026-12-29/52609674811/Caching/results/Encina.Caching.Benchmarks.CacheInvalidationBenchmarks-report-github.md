```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.18GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.68 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------------------- |----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  34.41 μs |   3.330 μs |  0.183 μs |  1.00 |    0.00 | 0.1831 |  17.13 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  77.14 μs |   6.155 μs |  0.337 μs |  2.24 |    0.01 | 0.1221 |  19.57 KB |        1.14 |
| Invalidation_SequentialCommands | 360.15 μs | 218.723 μs | 11.989 μs | 10.47 |    0.31 | 1.9531 |  172.1 KB |       10.05 |
