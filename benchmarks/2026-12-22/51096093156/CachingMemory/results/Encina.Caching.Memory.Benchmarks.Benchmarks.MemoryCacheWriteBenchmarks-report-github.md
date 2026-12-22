```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.14 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error    | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|---------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 1.707 μs | 1.533 μs | 0.0840 μs |  0.72 |    0.09 | 0.0076 |      - |     776 B |        1.10 |
| SetWithSlidingExpirationAsync | 2.423 μs | 5.275 μs | 0.2892 μs |  1.02 |    0.16 | 0.0076 | 0.0038 |     712 B |        1.01 |
| SetAsync                      | 2.420 μs | 6.714 μs | 0.3680 μs |  1.00 |    0.00 | 0.0076 | 0.0038 |     704 B |        1.00 |
