```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.59GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.66 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 2.179 μs | 0.3265 μs | 0.0179 μs |  0.72 |    0.06 | 0.0458 |      - |     776 B |        1.10 |
| SetWithSlidingExpirationAsync | 3.353 μs | 2.1255 μs | 0.1165 μs |  1.11 |    0.09 | 0.0420 | 0.0381 |     712 B |        1.01 |
| SetAsync                      | 3.027 μs | 4.7753 μs | 0.2618 μs |  1.00 |    0.00 | 0.0420 | 0.0381 |     704 B |        1.00 |
