```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.96 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                  | Mean       | Error      | StdDev     | Ratio | RatioSD | Gen0   | Gen1   | Gen2   | Allocated | Alloc Ratio |
|------------------------ |-----------:|-----------:|-----------:|------:|--------:|-------:|-------:|-------:|----------:|------------:|
| SetContext              | 172.956 ns |  0.9319 ns |  1.3659 ns |  1.00 |    0.00 | 0.0451 |      - |      - |     344 B |        1.00 |
| GetContext              |   4.692 ns |  0.0150 ns |  0.0220 ns |  0.03 |    0.00 |      - |      - |      - |         - |        0.00 |
| SetAndGetContext        | 189.605 ns |  1.9815 ns |  2.9044 ns |  1.10 |    0.02 | 0.0672 |      - |      - |     344 B |        1.00 |
| SetTenantChangedContext | 176.250 ns |  0.9986 ns |  1.4638 ns |  1.02 |    0.01 | 0.0451 |      - |      - |     344 B |        1.00 |
| SetGetAcrossAwait       | 847.145 ns | 22.8131 ns | 34.1456 ns |  4.90 |    0.20 | 0.0515 | 0.0019 | 0.0019 |     448 B |        1.30 |
| CreateNewAccessor       |   6.198 ns |  0.0290 ns |  0.0425 ns |  0.04 |    0.00 | 0.0028 |      - |      - |      24 B |        0.07 |
