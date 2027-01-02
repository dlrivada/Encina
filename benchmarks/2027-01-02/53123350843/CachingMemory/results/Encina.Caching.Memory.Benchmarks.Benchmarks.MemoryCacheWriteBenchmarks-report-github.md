```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.49GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.17 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error      | StdDev    | Median   | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|-----------:|----------:|---------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 1.195 μs |  0.6518 μs | 0.0357 μs | 1.178 μs |  0.49 |    0.03 | 0.0458 |      - |     776 B |        1.10 |
| SetWithSlidingExpirationAsync | 3.767 μs | 33.7875 μs | 1.8520 μs | 3.005 μs |  1.53 |    0.66 | 0.0420 | 0.0401 |     712 B |        1.01 |
| SetAsync                      | 2.462 μs |  2.3555 μs | 0.1291 μs | 2.506 μs |  1.00 |    0.00 | 0.0420 | 0.0381 |     704 B |        1.00 |
