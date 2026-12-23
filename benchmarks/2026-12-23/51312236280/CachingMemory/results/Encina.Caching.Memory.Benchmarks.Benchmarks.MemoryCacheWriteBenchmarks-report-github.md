```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.99 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 1.653 μs | 0.5203 μs | 0.0285 μs |  0.62 |    0.05 | 0.0076 |      - |     776 B |        1.10 |
| SetWithSlidingExpirationAsync | 2.588 μs | 8.4811 μs | 0.4649 μs |  0.98 |    0.17 | 0.0076 | 0.0038 |     712 B |        1.01 |
| SetAsync                      | 2.667 μs | 4.3327 μs | 0.2375 μs |  1.00 |    0.00 | 0.0076 | 0.0038 |     704 B |        1.00 |
