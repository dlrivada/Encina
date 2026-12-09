```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.23GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.04 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                        | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------ |---------:|----------:|----------:|------:|--------:|-------:|-------:|----------:|------------:|
| RemoveAsync                   | 2.119 μs | 0.0579 μs | 0.0032 μs |  0.61 |    0.01 | 0.0458 |      - |     776 B |        1.10 |
| SetWithSlidingExpirationAsync | 3.271 μs | 1.0750 μs | 0.0589 μs |  0.95 |    0.03 | 0.0420 | 0.0381 |     712 B |        1.01 |
| SetAsync                      | 3.449 μs | 1.6052 μs | 0.0880 μs |  1.00 |    0.00 | 0.0420 | 0.0381 |     704 B |        1.00 |
