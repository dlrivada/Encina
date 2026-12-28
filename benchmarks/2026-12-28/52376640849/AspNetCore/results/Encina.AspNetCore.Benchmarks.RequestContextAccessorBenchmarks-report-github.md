```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.55 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean       | Error       | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Gen2   | Allocated | Alloc Ratio |
|------------------------ |-----------:|------------:|----------:|------:|--------:|-------:|-------:|-------:|----------:|------------:|
| SetContext              | 180.236 ns |  12.0051 ns | 0.6580 ns |  1.00 |    0.00 | 0.0451 |      - |      - |     344 B |        1.00 |
| GetContext              |   4.712 ns |   0.5237 ns | 0.0287 ns |  0.03 |    0.00 |      - |      - |      - |         - |        0.00 |
| SetAndGetContext        | 193.984 ns |  53.7521 ns | 2.9463 ns |  1.08 |    0.01 | 0.0451 |      - |      - |     344 B |        1.00 |
| SetTenantChangedContext | 180.439 ns | 101.3773 ns | 5.5568 ns |  1.00 |    0.03 | 0.0451 |      - |      - |     344 B |        1.00 |
| SetGetAcrossAwait       | 863.030 ns | 105.6524 ns | 5.7912 ns |  4.79 |    0.03 | 0.0715 | 0.0019 | 0.0019 |     448 B |        1.30 |
| CreateNewAccessor       |   6.598 ns |   5.8052 ns | 0.3182 ns |  0.04 |    0.00 | 0.0029 |      - |      - |      24 B |        0.07 |
