```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.1 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 1.663 μs | 0.3404 μs | 0.0187 μs |  0.54 |    0.04 | 0.0458 |      - |     776 B |        1.10 |
| SetWithSlidingExpirationAsync | 3.247 μs | 5.6150 μs | 0.3078 μs |  1.05 |    0.11 | 0.0420 | 0.0381 |     712 B |        1.01 |
| SetAsync                      | 3.098 μs | 4.3454 μs | 0.2382 μs |  1.00 |    0.00 | 0.0420 | 0.0381 |     704 B |        1.00 |
