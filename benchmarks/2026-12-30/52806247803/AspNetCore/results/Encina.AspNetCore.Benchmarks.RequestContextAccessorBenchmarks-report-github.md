```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.9 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean         | Error       | StdDev     | Ratio | RatioSD | Gen0   | Gen1   | Gen2   | Allocated | Alloc Ratio |
|------------------------ |-------------:|------------:|-----------:|------:|--------:|-------:|-------:|-------:|----------:|------------:|
| SetContext              |   283.557 ns |   7.2401 ns |  0.3969 ns |  1.00 |    0.00 | 0.0448 |      - |      - |     344 B |        1.00 |
| GetContext              |     6.040 ns |   0.1815 ns |  0.0099 ns |  0.02 |    0.00 |      - |      - |      - |         - |        0.00 |
| SetAndGetContext        |   334.460 ns | 302.0366 ns | 16.5556 ns |  1.18 |    0.05 | 0.0448 |      - |      - |     344 B |        1.00 |
| SetTenantChangedContext |   301.600 ns |  72.5856 ns |  3.9787 ns |  1.06 |    0.01 | 0.0415 | 0.0010 | 0.0010 |     344 B |        1.00 |
| SetGetAcrossAwait       | 1,386.824 ns | 187.8874 ns | 10.2987 ns |  4.89 |    0.03 | 0.0687 | 0.0019 | 0.0019 |     448 B |        1.30 |
| CreateNewAccessor       |     7.987 ns |   2.7266 ns |  0.1495 ns |  0.03 |    0.00 | 0.0024 |      - |      - |      24 B |        0.07 |
