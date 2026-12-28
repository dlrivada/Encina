```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.41GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.8 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error      | StdDev   | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |----------:|-----------:|---------:|------:|--------:|--------:|-------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  21.40 μs |   6.298 μs | 0.345 μs |  1.00 |    0.00 |  1.0376 | 0.0305 |  17.21 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  30.94 μs |  18.495 μs | 1.014 μs |  1.45 |    0.05 |  1.1902 | 0.0305 |  19.45 KB |        1.13 |
| Invalidation_SequentialCommands | 222.20 μs | 164.888 μs | 9.038 μs | 10.39 |    0.39 | 10.4980 | 0.2441 |  172.1 KB |       10.00 |
