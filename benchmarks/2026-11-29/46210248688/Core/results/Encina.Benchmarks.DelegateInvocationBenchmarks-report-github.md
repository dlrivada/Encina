```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.62GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]    : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  MediumRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                  | Mean         | Error      | StdDev     | Ratio    | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------ |-------------:|-----------:|-----------:|---------:|--------:|-------:|-------:|----------:|------------:|
| CompiledDelegate        |     36.44 ns |   0.184 ns |   0.252 ns |     1.26 |    0.01 | 0.0067 |      - |     112 B |        1.00 |
| DirectCall              |     29.03 ns |   0.129 ns |   0.176 ns |     1.00 |    0.01 | 0.0067 |      - |     112 B |        1.00 |
| ExpressionCompilation   | 90,716.28 ns | 585.777 ns | 801.819 ns | 3,124.78 |   32.77 | 0.2441 | 0.1221 |    5283 B |       47.17 |
| GenericTypeConstruction |    130.84 ns |   0.832 ns |   1.246 ns |     4.51 |    0.05 | 0.0105 |      - |     176 B |        1.57 |
| MethodInfoInvoke        |     82.08 ns |   0.683 ns |   0.979 ns |     2.83 |    0.04 | 0.0105 |      - |     176 B |        1.57 |
