```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.03 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                          | Mean      | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------------------- |----------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  35.89 μs | 0.351 μs | 0.514 μs |  1.00 |    0.00 | 0.1831 |   17.2 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  80.50 μs | 0.926 μs | 1.385 μs |  2.24 |    0.05 | 0.1221 |  19.58 KB |        1.14 |
| Invalidation_SequentialCommands | 367.23 μs | 1.509 μs | 2.212 μs | 10.23 |    0.16 | 1.9531 | 172.09 KB |       10.00 |
