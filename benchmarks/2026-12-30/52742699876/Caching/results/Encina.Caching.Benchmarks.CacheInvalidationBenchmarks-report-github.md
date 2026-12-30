```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.83 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |----------:|----------:|---------:|------:|--------:|--------:|-------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  29.43 μs |  2.820 μs | 0.155 μs |  1.00 |    0.00 |  1.0376 | 0.0305 |   17.2 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  42.52 μs | 21.256 μs | 1.165 μs |  1.44 |    0.03 |  1.1597 |      - |  19.42 KB |        1.13 |
| Invalidation_SequentialCommands | 297.23 μs | 12.334 μs | 0.676 μs | 10.10 |    0.05 | 10.2539 |      - |  172.1 KB |       10.01 |
