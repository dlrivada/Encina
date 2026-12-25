```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.22GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.24 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                          | Mean      | Error    | StdDev   | Ratio | RatioSD | Gen0    | Allocated | Alloc Ratio |
|-------------------------------- |----------:|---------:|---------:|------:|--------:|--------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  40.99 μs | 0.558 μs | 0.800 μs |  1.00 |    0.00 |  1.0376 |  17.04 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  74.72 μs | 2.864 μs | 4.107 μs |  1.82 |    0.10 |  1.0986 |   19.5 KB |        1.14 |
| Invalidation_SequentialCommands | 418.43 μs | 0.924 μs | 1.383 μs | 10.21 |    0.20 | 10.2539 |  172.1 KB |       10.10 |
