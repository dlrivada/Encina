```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.64GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.96 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |----------:|----------:|---------:|------:|--------:|--------:|-------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  29.12 μs |  1.037 μs | 0.057 μs |  1.00 |    0.00 |  1.0376 | 0.0305 |  17.17 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  44.32 μs | 57.268 μs | 3.139 μs |  1.52 |    0.09 |  1.1597 | 0.0610 |  19.53 KB |        1.14 |
| Invalidation_SequentialCommands | 299.69 μs |  5.302 μs | 0.291 μs | 10.29 |    0.02 | 10.2539 |      - | 172.11 KB |       10.02 |
