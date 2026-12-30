```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.53GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.76 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error      | StdDev   | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |----------:|-----------:|---------:|------:|--------:|--------:|-------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  20.71 μs |  26.063 μs | 1.429 μs |  1.00 |    0.00 |  1.0376 | 0.0305 |  17.27 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  32.57 μs |   9.681 μs | 0.531 μs |  1.58 |    0.09 |  1.1597 |      - |  19.49 KB |        1.13 |
| Invalidation_SequentialCommands | 212.24 μs | 141.503 μs | 7.756 μs | 10.28 |    0.67 | 10.4980 | 0.2441 |  172.1 KB |        9.97 |
