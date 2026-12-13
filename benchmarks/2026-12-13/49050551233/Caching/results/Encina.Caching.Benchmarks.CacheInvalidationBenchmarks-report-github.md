```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.59 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                          | Mean      | Error    | StdDev   | Ratio | RatioSD | Gen0    | Allocated | Alloc Ratio |
|-------------------------------- |----------:|---------:|---------:|------:|--------:|--------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  39.99 μs | 0.298 μs | 0.437 μs |  1.00 |    0.00 |  1.0376 |  17.17 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  72.07 μs | 4.175 μs | 6.249 μs |  1.80 |    0.15 |  1.1597 |   19.4 KB |        1.13 |
| Invalidation_SequentialCommands | 415.97 μs | 1.469 μs | 2.106 μs | 10.40 |    0.12 | 10.2539 |  172.1 KB |       10.03 |
