```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.59GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.17 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |----------:|----------:|---------:|------:|--------:|--------:|-------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  29.09 μs |  2.250 μs | 0.123 μs |  1.00 |    0.00 |  1.0376 | 0.0305 |  17.27 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  44.68 μs | 55.529 μs | 3.044 μs |  1.54 |    0.09 |  1.1597 |      - |  19.63 KB |        1.14 |
| Invalidation_SequentialCommands | 294.37 μs | 22.130 μs | 1.213 μs | 10.12 |    0.05 | 10.2539 |      - | 172.11 KB |        9.96 |
