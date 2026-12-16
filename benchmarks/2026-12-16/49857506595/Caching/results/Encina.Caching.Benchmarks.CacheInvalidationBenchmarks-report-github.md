```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.15 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |----------:|----------:|---------:|------:|--------:|--------:|-------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  28.00 μs |  1.299 μs | 0.071 μs |  1.00 |    0.00 |  1.0681 | 0.0305 |  17.52 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  43.67 μs | 46.899 μs | 2.571 μs |  1.56 |    0.08 |  1.1597 |      - |  19.29 KB |        1.10 |
| Invalidation_SequentialCommands | 295.68 μs | 25.535 μs | 1.400 μs | 10.56 |    0.05 | 10.2539 |      - |  172.1 KB |        9.82 |
