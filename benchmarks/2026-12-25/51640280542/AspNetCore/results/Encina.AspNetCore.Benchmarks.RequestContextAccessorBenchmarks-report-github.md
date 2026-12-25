```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.56 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------ |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| SetContext              | 173.718 ns | 46.8725 ns | 2.5692 ns |  1.00 |    0.00 | 0.0451 |     344 B |        1.00 |
| GetContext              |   4.676 ns |  0.0645 ns | 0.0035 ns |  0.03 |    0.00 |      - |         - |        0.00 |
| SetAndGetContext        | 188.691 ns | 27.9717 ns | 1.5332 ns |  1.09 |    0.02 | 0.0453 |     344 B |        1.00 |
| SetTenantChangedContext | 174.393 ns | 33.3046 ns | 1.8255 ns |  1.00 |    0.02 | 0.0451 |     344 B |        1.00 |
| SetGetAcrossAwait       | 832.832 ns | 67.6310 ns | 3.7071 ns |  4.79 |    0.06 | 0.0887 |     448 B |        1.30 |
| CreateNewAccessor       |   6.147 ns |  0.6570 ns | 0.0360 ns |  0.04 |    0.00 | 0.0028 |      24 B |        0.07 |
