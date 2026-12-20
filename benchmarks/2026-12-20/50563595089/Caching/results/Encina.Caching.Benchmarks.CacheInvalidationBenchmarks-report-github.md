```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.19 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                          | Mean      | Error    | StdDev   | Ratio | RatioSD | Gen0    | Allocated | Alloc Ratio |
|-------------------------------- |----------:|---------:|---------:|------:|--------:|--------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  41.14 μs | 0.070 μs | 0.093 μs |  1.00 |    0.00 |  1.0376 |  17.09 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  74.71 μs | 2.862 μs | 4.105 μs |  1.82 |    0.10 |  1.0986 |  19.71 KB |        1.15 |
| Invalidation_SequentialCommands | 423.03 μs | 3.145 μs | 4.409 μs | 10.28 |    0.11 | 10.2539 | 172.09 KB |       10.07 |
