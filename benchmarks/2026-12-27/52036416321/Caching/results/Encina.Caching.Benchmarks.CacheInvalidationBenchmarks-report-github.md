```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.85 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                          | Mean      | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------------------- |----------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  40.59 μs | 0.399 μs | 0.597 μs |  1.00 |    0.00 | 0.6714 |  17.22 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  66.84 μs | 3.636 μs | 5.442 μs |  1.65 |    0.13 | 0.7324 |  19.21 KB |        1.12 |
| Invalidation_SequentialCommands | 415.94 μs | 0.913 μs | 1.310 μs | 10.25 |    0.15 | 6.8359 |  172.1 KB |        9.99 |
