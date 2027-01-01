```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.91 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error       | StdDev     | Ratio | RatioSD | Gen0   | Gen1   | Gen2   | Allocated | Alloc Ratio |
|------------------------ |-------------:|------------:|-----------:|------:|--------:|-------:|-------:|-------:|----------:|------------:|
| SetContext              |   259.529 ns | 163.7181 ns |  8.9739 ns |  1.00 |    0.00 | 0.0448 |      - |      - |     344 B |        1.00 |
| GetContext              |     6.022 ns |   0.7949 ns |  0.0436 ns |  0.02 |    0.00 |      - |      - |      - |         - |        0.00 |
| SetAndGetContext        |   327.666 ns |  67.1729 ns |  3.6820 ns |  1.26 |    0.04 | 0.0448 |      - |      - |     344 B |        1.00 |
| SetTenantChangedContext |   261.405 ns |  83.3054 ns |  4.5663 ns |  1.01 |    0.03 | 0.0448 |      - |      - |     344 B |        1.00 |
| SetGetAcrossAwait       | 1,074.289 ns | 719.0062 ns | 39.4112 ns |  4.14 |    0.18 | 0.0668 | 0.0019 | 0.0019 |     448 B |        1.30 |
| CreateNewAccessor       |     7.475 ns |   2.4574 ns |  0.1347 ns |  0.03 |    0.00 | 0.0026 | 0.0000 | 0.0000 |      24 B |        0.07 |
