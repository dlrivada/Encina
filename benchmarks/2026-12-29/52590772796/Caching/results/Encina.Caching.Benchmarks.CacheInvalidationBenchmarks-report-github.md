```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.26GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.7 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |----------:|----------:|---------:|------:|--------:|--------:|-------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  21.71 μs |  3.776 μs | 0.207 μs |  1.00 |    0.00 |  1.0376 | 0.0305 |   17.1 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  32.08 μs | 20.548 μs | 1.126 μs |  1.48 |    0.05 |  1.1597 |      - |  19.52 KB |        1.14 |
| Invalidation_SequentialCommands | 214.73 μs | 12.719 μs | 0.697 μs |  9.89 |    0.09 | 10.4980 | 0.2441 |  172.1 KB |       10.06 |
