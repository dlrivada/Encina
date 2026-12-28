```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.46GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.74 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                          | Mean      | Error     | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|-------------------------------- |----------:|----------:|---------:|------:|--------:|-------:|----------:|------------:|
| Invalidation_NoMatchingKeys     |  30.23 μs |  0.434 μs | 0.024 μs |  1.00 |    0.00 | 0.1831 |  17.22 KB |        1.00 |
| Invalidation_WithMatchingKeys   |  70.70 μs | 13.713 μs | 0.752 μs |  2.34 |    0.02 | 0.1221 |  19.36 KB |        1.12 |
| Invalidation_SequentialCommands | 302.49 μs | 16.561 μs | 0.908 μs | 10.01 |    0.03 | 1.9531 | 172.11 KB |       10.00 |
