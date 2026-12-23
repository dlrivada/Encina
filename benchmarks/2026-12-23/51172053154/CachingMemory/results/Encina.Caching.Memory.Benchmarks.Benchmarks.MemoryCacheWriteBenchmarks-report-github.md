```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.92 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 1.645 μs | 0.7178 μs | 0.0393 μs |  0.78 |    0.08 | 0.0076 |      - |     776 B |        1.10 |
| SetWithSlidingExpirationAsync | 2.488 μs | 3.1443 μs | 0.1723 μs |  1.19 |    0.14 | 0.0076 | 0.0038 |     712 B |        1.01 |
| SetAsync                      | 2.114 μs | 4.2006 μs | 0.2302 μs |  1.00 |    0.00 | 0.0076 | 0.0038 |     704 B |        1.00 |
