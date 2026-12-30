```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.28GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.53 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Gen1   | Gen2   | Allocated | Alloc Ratio |
|------------------------ |-----------:|-----------:|----------:|------:|--------:|-------:|-------:|-------:|----------:|------------:|
| SetContext              | 135.056 ns | 14.7503 ns | 0.8085 ns |  1.00 |    0.00 | 0.0610 | 0.0002 | 0.0002 |     344 B |        1.00 |
| GetContext              |   3.358 ns |  0.5515 ns | 0.0302 ns |  0.02 |    0.00 |      - |      - |      - |         - |        0.00 |
| SetAndGetContext        | 137.330 ns | 10.2416 ns | 0.5614 ns |  1.02 |    0.01 | 0.0672 |      - |      - |     344 B |        1.00 |
| SetTenantChangedContext | 136.577 ns | 62.5853 ns | 3.4305 ns |  1.01 |    0.02 | 0.0672 |      - |      - |     344 B |        1.00 |
| SetGetAcrossAwait       | 622.315 ns | 90.0364 ns | 4.9352 ns |  4.61 |    0.04 | 0.0496 | 0.0010 | 0.0010 |     448 B |        1.30 |
| CreateNewAccessor       |   4.974 ns |  1.0596 ns | 0.0581 ns |  0.04 |    0.00 | 0.0032 |      - |      - |      24 B |        0.07 |
