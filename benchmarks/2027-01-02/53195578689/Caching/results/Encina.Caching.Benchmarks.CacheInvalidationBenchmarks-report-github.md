```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.52GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.2 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |----------:|----------:|---------:|------:|--------:|--------:|-------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  20.99 μs |  9.620 μs | 0.527 μs |  1.00 |    0.00 |  1.0376 | 0.0305 |  17.11 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  29.59 μs | 24.537 μs | 1.345 μs |  1.41 |    0.06 |  1.1902 | 0.0305 |  19.45 KB |        1.14 |
| Invalidation_SequentialCommands | 207.28 μs | 27.125 μs | 1.487 μs |  9.88 |    0.22 | 10.4980 | 0.2441 |  172.1 KB |       10.06 |
