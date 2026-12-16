```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.14GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.92 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|-------------------------------- |----------:|----------:|---------:|------:|--------:|--------:|-------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  21.57 μs |  1.786 μs | 0.098 μs |  1.00 |    0.00 |  1.0376 | 0.0305 |  17.18 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  30.75 μs | 10.053 μs | 0.551 μs |  1.43 |    0.02 |  1.1597 |      - |  19.54 KB |        1.14 |
| Invalidation_SequentialCommands | 221.03 μs | 32.946 μs | 1.806 μs | 10.25 |    0.08 | 10.4980 | 0.2441 | 172.09 KB |       10.02 |
