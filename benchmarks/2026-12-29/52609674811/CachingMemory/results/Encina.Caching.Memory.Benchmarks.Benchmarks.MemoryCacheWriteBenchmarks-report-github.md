```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.77 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 2.160 μs | 0.5496 μs | 0.0301 μs |  0.68 |    0.05 | 0.0458 |      - |     776 B |        1.10 |
| SetWithSlidingExpirationAsync | 3.253 μs | 2.2878 μs | 0.1254 μs |  1.03 |    0.08 | 0.0420 | 0.0381 |     712 B |        1.01 |
| SetAsync                      | 3.179 μs | 4.7246 μs | 0.2590 μs |  1.00 |    0.00 | 0.0420 | 0.0381 |     704 B |        1.00 |
