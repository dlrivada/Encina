```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.5 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean       | Error       | StdDev     | Ratio | RatioSD | Gen0   | Gen1   | Gen2   | Allocated | Alloc Ratio |
|------------------------ |-----------:|------------:|-----------:|------:|--------:|-------:|-------:|-------:|----------:|------------:|
| SetContext              | 169.698 ns |  14.1822 ns |  0.7774 ns |  1.00 |    0.00 | 0.0672 |      - |      - |     344 B |        1.00 |
| GetContext              |   4.875 ns |   0.7682 ns |  0.0421 ns |  0.03 |    0.00 |      - |      - |      - |         - |        0.00 |
| SetAndGetContext        | 178.736 ns |  33.8367 ns |  1.8547 ns |  1.05 |    0.01 | 0.0672 |      - |      - |     344 B |        1.00 |
| SetTenantChangedContext | 172.297 ns |  38.3285 ns |  2.1009 ns |  1.02 |    0.01 | 0.0672 |      - |      - |     344 B |        1.00 |
| SetGetAcrossAwait       | 845.299 ns | 666.8208 ns | 36.5507 ns |  4.98 |    0.19 | 0.0553 | 0.0019 | 0.0019 |     448 B |        1.30 |
| CreateNewAccessor       |   6.433 ns |   7.8634 ns |  0.4310 ns |  0.04 |    0.00 | 0.0032 |      - |      - |      24 B |        0.07 |
