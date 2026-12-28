```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.93 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error       | StdDev     | Ratio | RatioSD | Gen0   | Gen1   | Gen2   | Allocated | Alloc Ratio |
|------------------------ |-------------:|------------:|-----------:|------:|--------:|-------:|-------:|-------:|----------:|------------:|
| SetContext              |   275.639 ns | 147.9677 ns |  8.1106 ns |  1.00 |    0.00 | 0.0448 |      - |      - |     344 B |        1.00 |
| GetContext              |     6.030 ns |   0.8809 ns |  0.0483 ns |  0.02 |    0.00 |      - |      - |      - |         - |        0.00 |
| SetAndGetContext        |   274.448 ns |  28.2570 ns |  1.5489 ns |  1.00 |    0.03 | 0.0401 | 0.0010 | 0.0010 |     344 B |        1.00 |
| SetTenantChangedContext |   302.574 ns |  88.6032 ns |  4.8566 ns |  1.10 |    0.03 | 0.0386 | 0.0005 | 0.0005 |     344 B |        1.00 |
| SetGetAcrossAwait       | 1,336.982 ns | 485.2087 ns | 26.5959 ns |  4.85 |    0.15 | 0.0668 | 0.0019 | 0.0019 |     448 B |        1.30 |
| CreateNewAccessor       |     7.305 ns |   0.5236 ns |  0.0287 ns |  0.03 |    0.00 | 0.0024 |      - |      - |      24 B |        0.07 |
