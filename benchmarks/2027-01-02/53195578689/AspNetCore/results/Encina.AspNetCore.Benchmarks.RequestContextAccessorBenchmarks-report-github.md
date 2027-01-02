```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.33GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.29 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Gen2   | Allocated | Alloc Ratio |
|------------------------ |-----------:|-----------:|----------:|------:|--------:|-------:|-------:|-------:|----------:|------------:|
| SetContext              | 182.867 ns |  9.9164 ns | 0.5436 ns |  1.00 |    0.00 | 0.0451 |      - |      - |     344 B |        1.00 |
| GetContext              |   4.870 ns |  0.7121 ns | 0.0390 ns |  0.03 |    0.00 |      - |      - |      - |         - |        0.00 |
| SetAndGetContext        | 194.277 ns | 31.8034 ns | 1.7433 ns |  1.06 |    0.01 | 0.0672 |      - |      - |     344 B |        1.00 |
| SetTenantChangedContext | 181.909 ns |  6.3040 ns | 0.3455 ns |  0.99 |    0.00 | 0.0451 |      - |      - |     344 B |        1.00 |
| SetGetAcrossAwait       | 866.981 ns | 85.6084 ns | 4.6925 ns |  4.74 |    0.03 | 0.0715 | 0.0019 | 0.0019 |     448 B |        1.30 |
| CreateNewAccessor       |   5.440 ns |  0.3778 ns | 0.0207 ns |  0.03 |    0.00 | 0.0024 |      - |      - |      24 B |        0.07 |
