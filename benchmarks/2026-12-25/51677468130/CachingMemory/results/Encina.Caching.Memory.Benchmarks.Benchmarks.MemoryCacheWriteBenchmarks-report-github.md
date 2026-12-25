```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.12GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.54 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 2.108 μs | 0.0502 μs | 0.0736 μs |  0.50 |    0.05 | 0.0458 |      - |     776 B |        1.10 |
| SetWithSlidingExpirationAsync | 4.246 μs | 0.2566 μs | 0.3841 μs |  1.01 |    0.13 | 0.0458 | 0.0420 |     823 B |        1.17 |
| SetAsync                      | 4.222 μs | 0.2877 μs | 0.4126 μs |  1.00 |    0.00 | 0.0420 | 0.0381 |     704 B |        1.00 |
