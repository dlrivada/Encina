```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.85 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error    | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|---------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 2.207 μs | 3.863 μs | 0.2118 μs |  0.70 |    0.08 | 0.0458 |      - |     776 B |        1.10 |
| SetWithSlidingExpirationAsync | 3.252 μs | 2.598 μs | 0.1424 μs |  1.03 |    0.10 | 0.0420 | 0.0381 |     712 B |        1.01 |
| SetAsync                      | 3.191 μs | 5.590 μs | 0.3064 μs |  1.00 |    0.00 | 0.0420 | 0.0381 |     704 B |        1.00 |
