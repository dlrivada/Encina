```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.81 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |----------:|----------:|---------:|------:|--------:|--------:|-------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  29.29 μs |  1.055 μs | 0.058 μs |  1.00 |    0.00 |  1.0376 | 0.0305 |  17.28 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  42.10 μs | 48.143 μs | 2.639 μs |  1.44 |    0.08 |  1.1597 |      - |  19.52 KB |        1.13 |
| Invalidation_SequentialCommands | 301.37 μs | 12.967 μs | 0.711 μs | 10.29 |    0.03 | 10.2539 |      - | 172.08 KB |        9.96 |
