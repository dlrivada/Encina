```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.09 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 2.116 μs | 0.3672 μs | 0.0201 μs |  0.60 |    0.03 | 0.0458 |      - |     776 B |        1.10 |
| SetWithSlidingExpirationAsync | 3.451 μs | 0.9678 μs | 0.0530 μs |  0.98 |    0.04 | 0.0420 | 0.0381 |     712 B |        1.01 |
| SetAsync                      | 3.541 μs | 3.0884 μs | 0.1693 μs |  1.00 |    0.00 | 0.0420 | 0.0381 |     704 B |        1.00 |
